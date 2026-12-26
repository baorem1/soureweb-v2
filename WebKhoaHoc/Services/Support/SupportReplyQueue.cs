using System.Text;
using System.Threading.Channels;
using System.Net;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Services
{
    public interface ISupportReplyQueue
    {
        ValueTask QueueAsync(int messageId, CancellationToken cancellationToken = default);
    }

    public sealed class SupportReplyQueue : BackgroundService, ISupportReplyQueue
    {
        private readonly Channel<int> _queue = Channel.CreateUnbounded<int>(
            new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<SupportReplyQueue> _logger;

        public SupportReplyQueue(IServiceScopeFactory scopeFactory, ILogger<SupportReplyQueue> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        public ValueTask QueueAsync(int messageId, CancellationToken cancellationToken = default) =>
            _queue.Writer.WriteAsync(messageId, cancellationToken);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var messageId in _queue.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await using var scope = _scopeFactory.CreateAsyncScope();
                    var processor = scope.ServiceProvider.GetRequiredService<SupportReplyProcessor>();
                    await processor.ProcessAsync(messageId, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to process queued support message {MessageId}", messageId);
                }
            }
        }
    }

    public sealed class SupportReplyProcessor
    {
        private const string ChatImageMarkerPrefix = "[[image:";
        private readonly AppDbContext _context;
        private readonly IChatbotService _webChatbotService;
        private readonly IMessengerChatbotService _messengerChatbotService;
        private readonly IFacebookMessengerService _facebookMessengerService;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<SupportReplyProcessor> _logger;

        public SupportReplyProcessor(
            AppDbContext context,
            IChatbotService webChatbotService,
            IMessengerChatbotService messengerChatbotService,
            IFacebookMessengerService facebookMessengerService,
            IWebHostEnvironment environment,
            ILogger<SupportReplyProcessor> logger)
        {
            _context = context;
            _webChatbotService = webChatbotService;
            _messengerChatbotService = messengerChatbotService;
            _facebookMessengerService = facebookMessengerService;
            _environment = environment;
            _logger = logger;
        }

        public async Task ProcessAsync(int messageId, CancellationToken cancellationToken)
        {
            var userMessage = await _context.TinNhans
                .Include(message => message.HoiThoai)
                .FirstOrDefaultAsync(message => message.Id == messageId, cancellationToken);
            if (userMessage == null ||
                userMessage.VaiTro != VaiTroTinNhan.KhachHang ||
                !userMessage.HoiThoai.AIDangBat ||
                userMessage.HoiThoai.TrangThai != TrangThaiHoiThoai.DangMo)
                return;

            if (userMessage.HoiThoai.Kenh == KenhChat.Facebook)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
                var nearbyMessages = await _context.TinNhans
                    .AsNoTracking()
                    .Where(message =>
                        message.HoiThoaiId == userMessage.HoiThoaiId &&
                        message.VaiTro == VaiTroTinNhan.KhachHang &&
                        message.Id > userMessage.Id &&
                        message.ThoiGian >= userMessage.ThoiGian.AddSeconds(-5) &&
                        message.ThoiGian <= userMessage.ThoiGian.AddSeconds(5))
                    .Select(message => message.Id)
                    .ToListAsync(cancellationToken);

                if (nearbyMessages.Count > 0)
                {
                    _logger.LogInformation(
                        "Deferring Messenger reply for message {MessageId}; a newer message in the same turn will handle the reply.",
                        userMessage.Id);
                    return;
                }
            }

            string reply;
            try
            {
                var recentMessages = await _context.TinNhans
                    .AsNoTracking()
                    .Where(message => message.HoiThoaiId == userMessage.HoiThoaiId && message.Id <= userMessage.Id)
                    .OrderByDescending(message => message.Id)
                    .Take(12)
                    .Select(message => new
                    {
                        message.Id,
                        message.TraLoiChoTinNhanId,
                        message.VaiTro,
                        message.NoiDung,
                        message.ThoiGian
                    })
                    .ToListAsync(cancellationToken);

                var recentUserMessageIds = recentMessages
                    .Where(message => message.VaiTro == VaiTroTinNhan.KhachHang)
                    .Select(message => message.Id)
                    .ToList();
                if (recentUserMessageIds.Count > 0)
                {
                    var earlierReplies = await _context.TinNhans
                        .AsNoTracking()
                        .Where(message =>
                            message.HoiThoaiId == userMessage.HoiThoaiId &&
                            message.VaiTro == VaiTroTinNhan.AI &&
                            message.TraLoiChoTinNhanId.HasValue &&
                            message.TraLoiChoTinNhanId.Value < userMessage.Id &&
                            recentUserMessageIds.Contains(message.TraLoiChoTinNhanId.Value))
                        .Select(message => new
                        {
                            message.Id,
                            message.TraLoiChoTinNhanId,
                            message.VaiTro,
                            message.NoiDung,
                            message.ThoiGian
                        })
                        .ToListAsync(cancellationToken);

                    recentMessages = recentMessages
                        .Concat(earlierReplies)
                        .DistinctBy(message => message.Id)
                        .OrderBy(message => message.TraLoiChoTinNhanId ?? message.Id)
                        .ThenBy(message => message.VaiTro == VaiTroTinNhan.KhachHang ? 0 : 1)
                        .ThenBy(message => message.Id)
                        .TakeLast(12)
                        .ToList();
                }

                var conversationHistory = new List<(ChatMessage Message, VaiTroTinNhan Role)>();
                foreach (var message in recentMessages)
                {
                    var fileName = string.Empty;
                    var hasImage = message.VaiTro == VaiTroTinNhan.KhachHang &&
                        TryGetImageFileName(message.NoiDung, out fileName);
                    var isCurrentTurnImage = hasImage &&
                        Math.Abs((message.ThoiGian - userMessage.ThoiGian).TotalSeconds) <= 5;
                    string? imageDataUrl = null;
                    if (isCurrentTurnImage)
                    {
                        var imagePath = Path.Combine(_environment.ContentRootPath, "App_Data", "chat-images", fileName);
                        var imageBytes = await File.ReadAllBytesAsync(imagePath, cancellationToken);
                        var contentType = Path.GetExtension(fileName).ToLowerInvariant() switch
                        {
                            ".jpg" => "image/jpeg",
                            ".png" => "image/png",
                            ".webp" => "image/webp",
                            _ => throw new InvalidOperationException("Unsupported chat image type.")
                        };
                        imageDataUrl = $"data:{contentType};base64,{Convert.ToBase64String(imageBytes)}";
                    }

                    var content = RemoveImageMarker(message.NoiDung);
                    if (hasImage && !isCurrentTurnImage)
                        content = $"{content}\n[Khách đã gửi một ảnh ở lượt trước.]";

                    conversationHistory.Add((
                        new ChatMessage(
                            message.VaiTro == VaiTroTinNhan.KhachHang ? "user" : "assistant",
                            content,
                            imageDataUrl),
                        message.VaiTro));
                }

                var mergedHistory = new List<ChatMessage>();
                foreach (var item in conversationHistory)
                {
                    if (item.Role == VaiTroTinNhan.KhachHang &&
                        mergedHistory.Count > 0 &&
                        mergedHistory[^1].Role == "user")
                    {
                        var previous = mergedHistory[^1];
                        mergedHistory[^1] = previous with
                        {
                            Content = $"{previous.Content}\n{item.Message.Content}".Trim(),
                            ImageDataUrl = previous.ImageDataUrl ?? item.Message.ImageDataUrl
                        };
                    }
                    else
                    {
                        mergedHistory.Add(item.Message);
                    }
                }

                reply = userMessage.HoiThoai.Kenh == KenhChat.Facebook
                    ? await _messengerChatbotService.GetResponseAsync(mergedHistory, cancellationToken)
                    : await _webChatbotService.GetResponseAsync(mergedHistory);
            }
            catch (HttpRequestException ex) when (
                userMessage.HoiThoai.Kenh == KenhChat.Facebook &&
                ex.StatusCode == HttpStatusCode.TooManyRequests)
            {
                _logger.LogError(ex, "Groq quota or rate limit exceeded for conversation {ConversationId}", userMessage.HoiThoaiId);
                reply = "Mình đã nhận được tin nhắn/ảnh, nhưng Groq đang giới hạn lượt sử dụng (HTTP 429). Bạn thử lại sau nhé.";
            }
            catch (HttpRequestException ex) when (userMessage.HoiThoai.Kenh == KenhChat.Facebook)
            {
                _logger.LogError(ex, "Groq API request failed for conversation {ConversationId}", userMessage.HoiThoaiId);
                reply = ex.StatusCode switch
                {
                    HttpStatusCode.BadRequest =>
                        "Groq từ chối yêu cầu (HTTP 400). Có thể model hoặc định dạng ảnh chưa được hỗ trợ; xem lỗi chi tiết trong Visual Studio Output.",
                    HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                        "Groq không chấp nhận API key hoặc tài khoản chưa được cấp quyền cho model. Kiểm tra cấu hình Groq trong User Secrets.",
                    HttpStatusCode.RequestEntityTooLarge =>
                        "Ảnh gửi lên quá lớn để xử lý. Bạn thử gửi ảnh nhỏ hơn nhé.",
                    _ =>
                        $"Groq đang gặp lỗi HTTP {(int?)ex.StatusCode}. Xem Visual Studio Output để biết chi tiết."
                };
            }
            catch (HttpRequestException ex) when (userMessage.HoiThoai.Kenh != KenhChat.Facebook)
            {
                _logger.LogError(
                    ex,
                    "OpenRouter API request failed for conversation {ConversationId} with status {StatusCode}",
                    userMessage.HoiThoaiId,
                    (int?)ex.StatusCode);
                reply = ex.StatusCode switch
                {
                    HttpStatusCode.BadRequest =>
                        "OpenRouter từ chối yêu cầu (HTTP 400). Có thể model hoặc nội dung yêu cầu không được hỗ trợ; kiểm tra Visual Studio Output.",
                    HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                        "OpenRouter không chấp nhận API key hoặc tài khoản chưa được cấp quyền. Kiểm tra OpenRouter:ApiKey trong User Secrets.",
                    HttpStatusCode.PaymentRequired =>
                        "Tài khoản OpenRouter đã hết hạn mức hoặc cần bổ sung credit.",
                    HttpStatusCode.TooManyRequests =>
                        "OpenRouter đang giới hạn lượt sử dụng (HTTP 429). Vui lòng thử lại sau.",
                    HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout =>
                        $"OpenRouter đang tạm lỗi (HTTP {(int)ex.StatusCode}). Vui lòng thử lại sau.",
                    _ when ex.StatusCode.HasValue =>
                        $"OpenRouter gặp lỗi HTTP {(int)ex.StatusCode}. Kiểm tra Visual Studio Output để biết chi tiết.",
                    _ =>
                        "Không kết nối được OpenRouter. Kiểm tra mạng và cấu hình OpenRouter trong User Secrets."
                };
            }
            catch (InvalidOperationException ex) when (
                userMessage.HoiThoai.Kenh != KenhChat.Facebook &&
                ex.Message == "Chưa cấu hình OpenRouter:ApiKey.")
            {
                _logger.LogError(ex, "OpenRouter API key is not configured.");
                reply = "Chưa cấu hình OpenRouter:ApiKey. Hãy thêm API key vào User Secrets rồi khởi động lại ứng dụng.";
            }
            catch (TaskCanceledException ex) when (userMessage.HoiThoai.Kenh != KenhChat.Facebook)
            {
                _logger.LogError(ex, "OpenRouter request timed out for conversation {ConversationId}", userMessage.HoiThoaiId);
                reply = "OpenRouter phản hồi quá thời gian chờ. Vui lòng thử lại sau.";
            }
            catch (Exception ex)
            {
                var errorReference = Guid.NewGuid().ToString("N")[..8];
                _logger.LogError(
                    ex,
                    "Chatbot failed for conversation {ConversationId}. Error reference {ErrorReference}",
                    userMessage.HoiThoaiId,
                    errorReference);
                var developmentDetails = string.Empty;
                if (_environment.IsDevelopment())
                {
                    var message = ex.Message.Replace('\r', ' ').Replace('\n', ' ').Trim();
                    if (message.Length > 300)
                        message = message[..300] + "...";
                    developmentDetails = $" Chi tiết lỗi local: {message}";
                }

                reply = userMessage.HoiThoai.Kenh == KenhChat.Facebook
                    ? "Xin lỗi, trợ lý AI đang tạm thời không khả dụng. Vui lòng thử lại sau."
                    : $"Trợ lý AI gặp lỗi nội bộ ({ex.GetType().Name}, mã {errorReference}).{developmentDetails}";
            }

            var aiMessage = new TinNhan
            {
                HoiThoaiId = userMessage.HoiThoaiId,
                TraLoiChoTinNhanId = userMessage.Id,
                VaiTro = VaiTroTinNhan.AI,
                NoiDung = reply,
                DaGui = userMessage.HoiThoai.Kenh != KenhChat.Facebook,
                LoiGui = string.Empty,
                MaTinNhanNenTang = string.Empty,
                MoHinhAI = "openrouter/auto",
                ThoiGian = DateTime.Now
            };
            if (userMessage.HoiThoai.Kenh == KenhChat.Facebook)
            {
                aiMessage.MoHinhAI = "groq";
                try
                {
                    await _facebookMessengerService.SendTextAsync(
                        userMessage.HoiThoai.MaKhachNenTang,
                        reply,
                        cancellationToken);
                    aiMessage.DaGui = true;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed sending Messenger reply for conversation {ConversationId}", userMessage.HoiThoaiId);
                    aiMessage.LoiGui = ex.Message.Length <= 500 ? ex.Message : ex.Message[..500];
                }
            }

            _context.TinNhans.Add(aiMessage);
            userMessage.HoiThoai.ThoiGianCapNhat = DateTime.Now;
            await _context.SaveChangesAsync(cancellationToken);
        }

        private static string RemoveImageMarker(string content)
        {
            if (!TryGetImageFileName(content, out _)) return content;
            var markerEnd = content.IndexOf("]]", StringComparison.Ordinal);
            return content[(markerEnd + 2)..].TrimStart();
        }

        private static bool TryGetImageFileName(string content, out string fileName)
        {
            fileName = string.Empty;
            if (!content.StartsWith(ChatImageMarkerPrefix, StringComparison.Ordinal)) return false;

            var markerEnd = content.IndexOf("]]", ChatImageMarkerPrefix.Length, StringComparison.Ordinal);
            if (markerEnd < 0) return false;

            var candidate = content[ChatImageMarkerPrefix.Length..markerEnd];
            var extension = Path.GetExtension(candidate).ToLowerInvariant();
            if (extension is not (".jpg" or ".png" or ".webp") ||
                !Guid.TryParseExact(Path.GetFileNameWithoutExtension(candidate), "N", out _))
                return false;

            fileName = candidate;
            return true;
        }
    }
}
