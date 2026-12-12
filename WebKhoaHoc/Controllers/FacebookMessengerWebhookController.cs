using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Controllers
{
    [ApiController]
    [Route("webhooks/facebook")]
    [IgnoreAntiforgeryToken]
    public sealed class FacebookMessengerWebhookController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ISupportReplyQueue _replyQueue;
        private readonly IConfiguration _configuration;
        private readonly ILogger<FacebookMessengerWebhookController> _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IWebHostEnvironment _environment;

        public FacebookMessengerWebhookController(
            AppDbContext context,
            ISupportReplyQueue replyQueue,
            IConfiguration configuration,
            ILogger<FacebookMessengerWebhookController> logger,
            IHttpClientFactory httpClientFactory,
            IWebHostEnvironment environment)
        {
            _context = context;
            _replyQueue = replyQueue;
            _configuration = configuration;
            _logger = logger;
            _httpClientFactory = httpClientFactory;
            _environment = environment;
        }

        [HttpGet]
        [RequestSizeLimit(1024 * 1024)]
        public IActionResult Verify()
        {
            var mode = Request.Query["hub.mode"].ToString();
            var verifyToken = Request.Query["hub.verify_token"].ToString();
            var challenge = Request.Query["hub.challenge"].ToString();
            var expectedToken = _configuration["FacebookMessenger:VerifyToken"];

            if (mode != "subscribe" || string.IsNullOrWhiteSpace(challenge) ||
                !FixedTimeEquals(verifyToken, expectedToken))
                return Forbid();

            return Content(challenge, "text/plain", Encoding.UTF8);
        }

        [HttpPost]
        [RequestSizeLimit(1024 * 1024)]
        public async Task<IActionResult> Receive(CancellationToken cancellationToken)
        {
            using var reader = new StreamReader(Request.Body, Encoding.UTF8);
            var payload = await reader.ReadToEndAsync(cancellationToken);
            if (!IsValidSignature(payload, Request.Headers["X-Hub-Signature-256"].ToString()))
                return Unauthorized();

            JsonDocument webhook;
            try
            {
                webhook = JsonDocument.Parse(payload);
            }
            catch (JsonException)
            {
                return BadRequest();
            }

            using (webhook)
            {
                if (!webhook.RootElement.TryGetProperty("object", out var objectType) ||
                    objectType.GetString() != "page")
                    return NotFound();

                var configuredPageId = _configuration["FacebookMessenger:PageId"];
                var facebookChannel = await _context.CauHinhKenhs
                    .AsNoTracking()
                    .FirstOrDefaultAsync(channel =>
                        channel.Kenh == KenhChat.Facebook &&
                        channel.KichHoat,
                        cancellationToken);
                var autoReplyEnabled = facebookChannel?.BatAI ??
                    _configuration.GetValue("FacebookMessenger:EnableAutoReply", true);
                if (string.IsNullOrWhiteSpace(configuredPageId))
                    return StatusCode(StatusCodes.Status503ServiceUnavailable);
                if (!webhook.RootElement.TryGetProperty("entry", out var entries) ||
                    entries.ValueKind != JsonValueKind.Array)
                    return Ok("EVENT_RECEIVED");

                foreach (var entry in entries.EnumerateArray())
                {
                    if (!entry.TryGetProperty("id", out var pageId) ||
                        pageId.GetString() != configuredPageId ||
                        !entry.TryGetProperty("messaging", out var events) ||
                        events.ValueKind != JsonValueKind.Array)
                        continue;

                    foreach (var eventItem in events.EnumerateArray())
                    {
                        if (!TryReadIncomingMessage(
                            eventItem,
                            out var senderId,
                            out var messageId,
                            out var messageText,
                            out var timestamp,
                            out var attachmentUrl))
                            continue;

                        if (await _context.TinNhans.AnyAsync(
                            message => message.MaTinNhanNenTang == messageId && message.HoiThoai.Kenh == KenhChat.Facebook,
                            cancellationToken))
                            continue;

                        var conversation = await _context.HoiThoais
                            .Where(item => item.Kenh == KenhChat.Facebook &&
                                item.MaKhachNenTang == senderId &&
                                item.TrangThai != TrangThaiHoiThoai.DaDong)
                            .OrderByDescending(item => item.ThoiGianCapNhat)
                            .FirstOrDefaultAsync(cancellationToken);

                        if (attachmentUrl != null)
                        {
                            try
                            {
                                var imageFileName = await DownloadMessengerImageAsync(attachmentUrl, cancellationToken);
                                messageText = $"[[image:{imageFileName}]] {messageText}";
                            }
                            catch (Exception ex) when (
                                ex is HttpRequestException or IOException ||
                                ex is TaskCanceledException && !cancellationToken.IsCancellationRequested)
                            {
                                _logger.LogError(ex, "Failed to download Messenger image for message {MessageId}", messageId);
                                return StatusCode(StatusCodes.Status503ServiceUnavailable);
                            }
                        }

                        if (conversation == null)
                        {
                            conversation = new HoiThoai
                            {
                                Kenh = KenhChat.Facebook,
                                MaKhachNenTang = senderId,
                                TenKhach = "Khách Messenger",
                                SoDienThoai = string.Empty,
                                UserId = null,
                                AIDangBat = autoReplyEnabled,
                                TrangThai = TrangThaiHoiThoai.DangMo,
                                ThoiGianTao = DateTime.Now,
                                ThoiGianCapNhat = DateTime.Now
                            };
                            _context.HoiThoais.Add(conversation);
                            await _context.SaveChangesAsync(cancellationToken);
                        }

                        var userMessage = new TinNhan
                        {
                            HoiThoai = conversation,
                            VaiTro = VaiTroTinNhan.KhachHang,
                            NoiDung = messageText,
                            MaTinNhanNenTang = messageId,
                            ThoiGian = timestamp ?? DateTime.Now,
                            DaGui = true,
                            LoiGui = string.Empty,
                            MoHinhAI = string.Empty
                        };
                        _context.TinNhans.Add(userMessage);
                        conversation.ThoiGianCapNhat = DateTime.Now;
                        await _context.SaveChangesAsync(cancellationToken);

                        if (autoReplyEnabled && conversation.AIDangBat &&
                            conversation.TrangThai == TrangThaiHoiThoai.DangMo)
                            await _replyQueue.QueueAsync(userMessage.Id, cancellationToken);
                    }
                }
            }

            _logger.LogInformation("Received Facebook Messenger webhook event.");
            return Ok("EVENT_RECEIVED");
        }

        private bool IsValidSignature(string payload, string signatureHeader)
        {
            var appSecret = _configuration["FacebookMessenger:AppSecret"];
            if (string.IsNullOrWhiteSpace(appSecret) || !signatureHeader.StartsWith("sha256=", StringComparison.Ordinal))
                return false;

            try
            {
                var suppliedSignature = Convert.FromHexString(signatureHeader["sha256=".Length..]);
                using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(appSecret));
                var expectedSignature = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
                return CryptographicOperations.FixedTimeEquals(suppliedSignature, expectedSignature);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static bool FixedTimeEquals(string supplied, string? expected)
        {
            if (string.IsNullOrEmpty(expected)) return false;
            var suppliedBytes = Encoding.UTF8.GetBytes(supplied);
            var expectedBytes = Encoding.UTF8.GetBytes(expected);
            return suppliedBytes.Length == expectedBytes.Length &&
                CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes);
        }

        private static bool TryReadIncomingMessage(
            JsonElement eventItem,
            out string senderId,
            out string messageId,
            out string messageText,
            out DateTime? timestamp,
            out string? imageUrl)
        {
            senderId = string.Empty;
            messageId = string.Empty;
            messageText = string.Empty;
            timestamp = null;
            imageUrl = null;

            if (!eventItem.TryGetProperty("sender", out var sender) ||
                !sender.TryGetProperty("id", out var senderValue) ||
                string.IsNullOrWhiteSpace(senderId = senderValue.GetString() ?? string.Empty) ||
                !eventItem.TryGetProperty("message", out var message) ||
                (message.TryGetProperty("is_echo", out var isEcho) && isEcho.ValueKind == JsonValueKind.True) ||
                !message.TryGetProperty("mid", out var messageValue) ||
                string.IsNullOrWhiteSpace(messageId = messageValue.GetString() ?? string.Empty))
                return false;

            if (message.TryGetProperty("text", out var textValue))
                messageText = textValue.GetString() ?? string.Empty;
            var hasAttachments = false;
            if (message.TryGetProperty("attachments", out var messageAttachments) &&
                messageAttachments.ValueKind == JsonValueKind.Array)
            {
                hasAttachments = messageAttachments.GetArrayLength() > 0;
                foreach (var attachment in messageAttachments.EnumerateArray())
                {
                    if (!attachment.TryGetProperty("type", out var type) ||
                        type.GetString() != "image" ||
                        !attachment.TryGetProperty("payload", out var attachmentPayload) ||
                        !attachmentPayload.TryGetProperty("url", out var urlValue) ||
                        !Uri.TryCreate(urlValue.GetString(), UriKind.Absolute, out var parsedUrl))
                        continue;

                    imageUrl = parsedUrl.ToString();
                    break;
                }
            }

            if (string.IsNullOrWhiteSpace(messageText))
            {
                if (imageUrl != null)
                    messageText = "Khách đã gửi ảnh. Hãy xem ảnh và trả lời câu hỏi dựa trên nội dung ảnh.";
                else if (hasAttachments)
                    messageText = "Khách gửi tệp đính kèm không phải ảnh được hỗ trợ.";
                else
                    return false;
            }

            if (eventItem.TryGetProperty("timestamp", out var timestampValue) &&
                timestampValue.TryGetInt64(out var unixMilliseconds))
                timestamp = DateTimeOffset.FromUnixTimeMilliseconds(unixMilliseconds).LocalDateTime;

            return true;
        }

        private async Task<string> DownloadMessengerImageAsync(string imageUrl, CancellationToken cancellationToken)
        {
            if (!Uri.TryCreate(imageUrl, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                uri.Port != 443 ||
                !IsFacebookImageHost(uri.Host))
                throw new InvalidDataException("Messenger image URL is not from an allowed Facebook CDN host.");

            var client = _httpClientFactory.CreateClient("FacebookAttachment");
            using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"Messenger image download returned HTTP {(int)response.StatusCode}.");
            if (response.Content.Headers.ContentLength is > 5_242_880)
                throw new InvalidDataException("Messenger image exceeds the 5 MB limit.");

            await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var output = new MemoryStream();
            var buffer = new byte[81920];
            int bytesRead;
            while ((bytesRead = await input.ReadAsync(buffer, cancellationToken)) > 0)
            {
                if (output.Length + bytesRead > 5_242_880)
                    throw new InvalidDataException("Messenger image exceeds the 5 MB limit.");
                await output.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
            }

            var imageBytes = output.ToArray();
            var extension = GetValidatedImageExtension(imageBytes);
            var fileName = $"{Guid.NewGuid():N}{extension}";
            var imageDirectory = Path.Combine(_environment.ContentRootPath, "App_Data", "chat-images");
            Directory.CreateDirectory(imageDirectory);
            await System.IO.File.WriteAllBytesAsync(
                Path.Combine(imageDirectory, fileName),
                imageBytes,
                cancellationToken);
            return fileName;
        }

        private static bool IsFacebookImageHost(string host) =>
            host.Equals("fbcdn.net", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".fbcdn.net", StringComparison.OrdinalIgnoreCase) ||
            host.Equals("fbsbx.com", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".fbsbx.com", StringComparison.OrdinalIgnoreCase);

        private static string GetValidatedImageExtension(byte[] bytes)
        {
            if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
                return ".jpg";
            if (bytes.Length >= 8 &&
                bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
                return ".png";
            if (bytes.Length >= 12 &&
                Encoding.ASCII.GetString(bytes, 0, 4) == "RIFF" &&
                Encoding.ASCII.GetString(bytes, 8, 4) == "WEBP")
                return ".webp";

            throw new InvalidDataException("Messenger attachment is not a supported JPEG, PNG, or WebP image.");
        }
    }
}
