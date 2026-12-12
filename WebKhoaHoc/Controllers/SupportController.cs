using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebKhoaHoc.Data;
using WebKhoaHoc.Helpers;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.ViewModels;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Controllers
{
    [Route("Support")]
    public class SupportController : Controller
    {
        private const long MaxChatImageSize = 5 * 1024 * 1024;
        private const string ChatImageMarkerPrefix = "[[image:";
        private readonly AppDbContext _context;
        private readonly ISupportReplyQueue _replyQueue;
        private readonly IWebHostEnvironment _environment;

        public SupportController(
            AppDbContext context,
            ISupportReplyQueue replyQueue,
            IWebHostEnvironment environment)
        {
            _context = context;
            _replyQueue = replyQueue;
            _environment = environment;
        }

        [HttpPost("send")]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("support-chat")]
        public async Task<IActionResult> Send([FromBody] SupportMessageRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Message))
                return BadRequest(new { message = "Nội dung tin nhắn không được để trống." });

            var conversation = await GetOrCreateConversation(request.ConversationId);
            if (conversation == null) return NotFound();

            var result = await SaveUserMessage(conversation, request.Message.Trim(), null);
            return Ok(new { conversationId = conversation.Id, messageId = result.MessageId, aiPending = result.AiPending });
        }

        [HttpPost("send-image")]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("support-chat")]
        [RequestSizeLimit(MaxChatImageSize + 64 * 1024)]
        public async Task<IActionResult> SendImage([FromForm] SupportImageMessageRequest request)
        {
            if (request.Image == null || request.Image.Length == 0)
                return BadRequest(new { message = "Vui lòng chọn ảnh cần gửi." });
            if (request.Image.Length > MaxChatImageSize)
                return BadRequest(new { message = "Ảnh vượt quá giới hạn 5 MB." });

            var imageBytes = new byte[checked((int)request.Image.Length)];
            await using (var stream = request.Image.OpenReadStream())
            {
                await stream.ReadExactlyAsync(imageBytes);
            }

            var (contentType, extension) = UploadFileValidator.DetectImageType(imageBytes);
            if (contentType == null)
                return BadRequest(new { message = "Chỉ hỗ trợ ảnh JPEG, PNG hoặc WebP." });

            var conversation = await GetOrCreateConversation(request.ConversationId);
            if (conversation == null) return NotFound();

            var fileName = Guid.NewGuid().ToString("N") + extension;
            var imageDirectory = Path.Combine(_environment.ContentRootPath, "App_Data", "chat-images");
            Directory.CreateDirectory(imageDirectory);
            await System.IO.File.WriteAllBytesAsync(Path.Combine(imageDirectory, fileName), imageBytes);

            var message = string.IsNullOrWhiteSpace(request.Message)
                ? "Hãy mô tả ảnh này và tư vấn khóa học liên quan nếu phù hợp."
                : request.Message.Trim();
            var result = await SaveUserMessage(conversation, message, fileName);

            return Ok(new { conversationId = conversation.Id, messageId = result.MessageId, aiPending = result.AiPending });
        }

        private async Task<(int MessageId, bool AiPending)> SaveUserMessage(
            HoiThoai conversation,
            string message,
            string? imageFileName)
        {
            var storedContent = imageFileName != null
                ? $"{ChatImageMarkerPrefix}{imageFileName}]]\n{message}"
                : message;
            var userMessage = new TinNhan
            {
                HoiThoaiId = conversation.Id,
                VaiTro = VaiTroTinNhan.KhachHang,
                NoiDung = storedContent,
                DaGui = true,
                LoiGui = "",
                MaTinNhanNenTang = "",
                MoHinhAI = "",
                ThoiGian = DateTime.Now
            };
            _context.TinNhans.Add(userMessage);
            conversation.ThoiGianCapNhat = DateTime.Now;
            await _context.SaveChangesAsync();

            var aiPending = conversation.AIDangBat && conversation.TrangThai == TrangThaiHoiThoai.DangMo;
            if (aiPending)
                await _replyQueue.QueueAsync(userMessage.Id);

            return (userMessage.Id, aiPending);
        }

        private static bool HasImageMarker(string content) => TryGetImageFileName(content, out _);

        private static string RemoveImageMarker(string content)
        {
            if (!TryGetImageFileName(content, out _)) return content;
            var markerEnd = content.IndexOf("]]", StringComparison.Ordinal);
            return content[(markerEnd + 2)..].TrimStart();
        }

        private static bool TryGetImageFileName(string content, out string fileName)
        {
            fileName = "";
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

        [HttpGet("image/{messageId:int}")]
        public async Task<IActionResult> Image(int messageId)
        {
            var message = await _context.TinNhans
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == messageId && m.VaiTro == VaiTroTinNhan.KhachHang);
            if (message == null || await GetOrCreateConversation(message.HoiThoaiId) == null)
                return NotFound();
            if (!TryGetImageFileName(message.NoiDung, out var fileName))
                return NotFound();

            var imagePath = Path.Combine(_environment.ContentRootPath, "App_Data", "chat-images", fileName);
            if (!System.IO.File.Exists(imagePath))
                return NotFound();

            var contentType = Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".jpg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };

            return PhysicalFile(imagePath, contentType);
        }

        [HttpGet("messages/{id:int}")]
        public async Task<IActionResult> Messages(int id, int? beforeId = null, int? afterId = null)
        {
            var conversation = await GetOrCreateConversation(id);
            if (conversation == null) return NotFound();

            var query = _context.TinNhans
                .AsNoTracking()
                .Where(m => m.HoiThoaiId == id);

            if (beforeId.HasValue)
                query = query.Where(m => m.Id < beforeId.Value);
            else if (afterId.HasValue)
                query = query.Where(m => m.Id > afterId.Value);

            var orderedQuery = beforeId.HasValue || !afterId.HasValue
                ? query.OrderByDescending(m => m.Id).Take(20).OrderBy(m => m.Id)
                : query.OrderBy(m => m.Id).Take(20);

            var messages = await orderedQuery
                .Select(m => new
                {
                    m.Id,
                    Role = m.VaiTro,
                    m.NoiDung,
                    m.ThoiGian
                })
                .ToListAsync();

            return Ok(messages);
        }

        [HttpGet("current")]
        public async Task<IActionResult> CurrentConversation()
        {
            var conversation = await GetOrCreateConversation(null);
            if (conversation == null) return NotFound();

            return Ok(new { conversationId = conversation.Id });
        }

        [HttpPost("new")]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("support-chat")]
        public async Task<IActionResult> NewConversation()
        {
            var (userId, key) = GetCurrentVisitorKey();
            var conversation = await CreateConversation(userId, key);

            return Ok(new { conversationId = conversation.Id });
        }

        private async Task<HoiThoai?> GetOrCreateConversation(int? conversationId)
        {
            var (userId, key) = GetCurrentVisitorKey();

            if (conversationId.HasValue)
            {
                return await _context.HoiThoais.FirstOrDefaultAsync(h =>
                    h.Id == conversationId.Value &&
                    (userId != null
                        ? h.UserId == userId
                        : h.UserId == null && h.MaKhachNenTang == key));
            }

            var conversation = await _context.HoiThoais
                .Where(h => h.MaKhachNenTang == key && h.TrangThai != TrangThaiHoiThoai.DaDong)
                .OrderByDescending(h => h.ThoiGianCapNhat)
                .FirstOrDefaultAsync();

            if (conversation != null) return conversation;

            return await CreateConversation(userId, key);
        }

        private (string? UserId, string Key) GetCurrentVisitorKey()
        {
            var userId = User.Identity?.IsAuthenticated == true
                ? User.FindFirstValue(ClaimTypes.NameIdentifier)
                : null;
            if (userId != null)
                return (userId, userId);

            HttpContext.Session.SetString("support-chat", "1");
            return (null, $"web-{HttpContext.Session.Id}");
        }

        private async Task<HoiThoai> CreateConversation(string? userId, string key)
        {
            var webChannel = await _context.CauHinhKenhs
                .AsNoTracking()
                .FirstOrDefaultAsync(channel =>
                    channel.Kenh == KenhChat.Web &&
                    channel.KichHoat);
            var aiEnabled = webChannel?.BatAI ?? true;
            var conversation = new HoiThoai
            {
                Kenh = KenhChat.Web,
                MaKhachNenTang = key,
                TenKhach = User.Identity?.IsAuthenticated == true ? User.FindFirst("HoTen")?.Value ?? User.Identity.Name : "Khách web",
                SoDienThoai = "", // Fix lỗi NULL
                UserId = userId,
                AIDangBat = aiEnabled,
                TrangThai = TrangThaiHoiThoai.DangMo,
                ThoiGianTao = DateTime.Now,
                ThoiGianCapNhat = DateTime.Now
            };
            _context.HoiThoais.Add(conversation);
            await _context.SaveChangesAsync();
            return conversation;
        }
    }
}