using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.ViewModels;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ChamSocKhachHangController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly IFacebookMessengerService _facebookMessengerService;
        private readonly ILogger<ChamSocKhachHangController> _logger;

        public ChamSocKhachHangController(
            AppDbContext context,
            IWebHostEnvironment environment,
            IFacebookMessengerService facebookMessengerService,
            ILogger<ChamSocKhachHangController> logger)
        {
            _context = context;
            _environment = environment;
            _facebookMessengerService = facebookMessengerService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            int? id,
            string? q,
            TrangThaiHoiThoai? trangThai,
            KenhChat? kenh)
        {
            var conversationQuery = _context.HoiThoais
                .Include(h => h.TinNhans)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var keyword = q.Trim().ToLower();
                conversationQuery = conversationQuery.Where(conversation =>
                    conversation.TenKhach.ToLower().Contains(keyword) ||
                    conversation.MaKhachNenTang.ToLower().Contains(keyword) ||
                    conversation.TinNhans.Any(message => message.NoiDung.ToLower().Contains(keyword)));
            }
            if (trangThai.HasValue)
                conversationQuery = conversationQuery.Where(conversation => conversation.TrangThai == trangThai.Value);
            if (kenh.HasValue)
                conversationQuery = conversationQuery.Where(conversation => conversation.Kenh == kenh.Value);

            var conversations = await conversationQuery
                .OrderByDescending(h => h.TrangThai == TrangThaiHoiThoai.CanNhanVien)
                .ThenByDescending(h => h.ThoiGianCapNhat)
                .ToListAsync();

            var viewModel = new AdminSupportViewModel
            {
                Conversations = conversations.Select(MapConversation).ToList()
            };
            var webChannel = await _context.CauHinhKenhs
                .AsNoTracking()
                .FirstOrDefaultAsync(channel => channel.Kenh == KenhChat.Web);
            var facebookChannel = await _context.CauHinhKenhs
                .AsNoTracking()
                .FirstOrDefaultAsync(channel => channel.Kenh == KenhChat.Facebook);
            ViewBag.WebAIEnabled = webChannel?.BatAI ?? true;
            ViewBag.FacebookAIEnabled = facebookChannel?.BatAI ?? true;
            ViewBag.Search = q;
            ViewBag.TrangThai = trangThai;
            ViewBag.Kenh = kenh;
            ViewBag.TongHoiThoai = await _context.HoiThoais.CountAsync();
            ViewBag.HoiThoaiCanXuLy = await _context.HoiThoais
                .CountAsync(conversation => conversation.TrangThai == TrangThaiHoiThoai.CanNhanVien);
            ViewBag.HoiThoaiDangMo = await _context.HoiThoais
                .CountAsync(conversation => conversation.TrangThai == TrangThaiHoiThoai.DangMo);

            if (id.HasValue)
            {
                viewModel.SelectedConversation = viewModel.Conversations.FirstOrDefault(c => c.Id == id.Value);
            }
            else
            {
                viewModel.SelectedConversation = viewModel.Conversations.FirstOrDefault();
            }

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleChannelAI(KenhChat kenh, bool enabled)
        {
            var channel = await _context.CauHinhKenhs
                .FirstOrDefaultAsync(item => item.Kenh == kenh);
            if (channel == null)
            {
                channel = new CauHinhKenh
                {
                    Kenh = kenh,
                    TenKenh = kenh == KenhChat.Web
                        ? "Website Chat"
                        : "Facebook Page",
                    MaTaiKhoan = string.Empty,
                    AccessToken = string.Empty,
                    VerifyToken = string.Empty,
                    AppSecret = string.Empty,
                    BatAI = enabled,
                    KichHoat = true
                };
                _context.CauHinhKenhs.Add(channel);
            }
            else
            {
                channel.BatAI = enabled;
                channel.KichHoat = true;
            }

            var openConversations = await _context.HoiThoais
                .Where(conversation =>
                    conversation.Kenh == kenh &&
                    conversation.TrangThai != TrangThaiHoiThoai.DaDong)
                .ToListAsync();
            foreach (var conversation in openConversations)
            {
                conversation.AIDangBat = enabled;
                if (!enabled)
                {
                    conversation.TrangThai = TrangThaiHoiThoai.CanNhanVien;
                }
                conversation.ThoiGianCapNhat = DateTime.Now;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = enabled
                ? $"Đã bật chatbot AI cho {(kenh == KenhChat.Web ? "Website" : "Facebook Page")}."
                : $"Đã tắt chatbot AI cho {(kenh == KenhChat.Web ? "Website" : "Facebook Page")}; hội thoại mới sẽ chờ nhân viên.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TakeOver(int id)
        {
            var conversation = await _context.HoiThoais.FindAsync(id);
            if (conversation == null) return NotFound();

            conversation.AIDangBat = false;
            conversation.TrangThai = TrangThaiHoiThoai.CanNhanVien;
            conversation.ThoiGianCapNhat = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã tiếp nhận hội thoại. AI đã được tắt cho khách này.";
            return RedirectToAction(nameof(Index), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage(int id, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                TempData["Error"] = "Vui lòng nhập nội dung phản hồi.";
                return RedirectToAction(nameof(Index), new { id });
            }

            var conversation = await _context.HoiThoais.FindAsync(id);
            if (conversation == null) return NotFound();

            conversation.AIDangBat = false;
            conversation.TrangThai = TrangThaiHoiThoai.CanNhanVien;
            conversation.ThoiGianCapNhat = DateTime.Now;
            var reply = new TinNhan
            {
                HoiThoaiId = id,
                VaiTro = VaiTroTinNhan.NhanVien,
                NoiDung = message.Trim(),
                DaGui = conversation.Kenh != KenhChat.Facebook,
                LoiGui = string.Empty,
                MaTinNhanNenTang = string.Empty,
                MoHinhAI = string.Empty,
                ThoiGian = DateTime.Now
            };
            _context.TinNhans.Add(reply);

            await _context.SaveChangesAsync();

            if (conversation.Kenh == KenhChat.Facebook)
            {
                Exception? sendError = null;
                try
                {
                    await _facebookMessengerService.SendTextAsync(
                        conversation.MaKhachNenTang,
                        reply.NoiDung,
                        HttpContext.RequestAborted);
                }
                catch (OperationCanceledException ex) when (!HttpContext.RequestAborted.IsCancellationRequested)
                {
                    sendError = ex;
                }
                catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or ArgumentException)
                {
                    sendError = ex;
                }

                if (sendError != null)
                {
                    reply.DaGui = false;
                    reply.LoiGui = sendError.Message.Length <= 500 ? sendError.Message : sendError.Message[..500];
                    conversation.ThoiGianCapNhat = DateTime.Now;
                    await _context.SaveChangesAsync();
                    _logger.LogError(sendError, "Failed sending staff reply to Messenger conversation {ConversationId}", id);
                    TempData["Error"] = "Đã lưu phản hồi nhưng gửi Messenger thất bại. Kiểm tra cấu hình hoặc trạng thái cuộc trò chuyện.";
                    return RedirectToAction(nameof(Index), new { id });
                }

                reply.DaGui = true;
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Đã gửi phản hồi cho khách hàng.";
            return RedirectToAction(nameof(Index), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Close(int id)
        {
            var conversation = await _context.HoiThoais.FindAsync(id);
            if (conversation == null) return NotFound();

            conversation.TrangThai = TrangThaiHoiThoai.DaDong;
            conversation.AIDangBat = false;
            conversation.ThoiGianCapNhat = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã đóng hội thoại.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Image(int messageId)
        {
            var message = await _context.TinNhans
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == messageId && m.VaiTro == VaiTroTinNhan.KhachHang);
            if (message == null || !TryGetImageFileName(message.NoiDung, out var fileName))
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

        private static SupportConversationViewModel MapConversation(HoiThoai conversation)
        {
            var messages = conversation.TinNhans
                .OrderBy(m => m.ThoiGian)
                .Select(m =>
                {
                    var hasImage = TryGetImageFileName(m.NoiDung, out _);
                    return new SupportMessageViewModel
                    {
                        Id = m.Id,
                        SenderRole = m.VaiTro,
                        Content = hasImage ? RemoveImageMarker(m.NoiDung) : m.NoiDung,
                        ImageUrl = hasImage ? $"/Admin/ChamSocKhachHang/Image?messageId={m.Id}" : null,
                        SentAt = m.ThoiGian,
                        SentSuccessfully = m.DaGui
                    };
                })
                .ToList();

            return new SupportConversationViewModel
            {
                Id = conversation.Id,
                CustomerName = string.IsNullOrWhiteSpace(conversation.TenKhach) ? "Khách vãng lai" : conversation.TenKhach,
                PhoneNumber = conversation.SoDienThoai,
                Channel = conversation.Kenh,
                Status = conversation.TrangThai,
                AIEnabled = conversation.AIDangBat,
                UpdatedAt = conversation.ThoiGianCapNhat,
                LastMessage = GetLastMessagePreview(messages.LastOrDefault()),
                Messages = messages
            };
        }

        private static string GetLastMessagePreview(SupportMessageViewModel? message)
        {
            if (message == null) return "Chưa có tin nhắn";
            if (message.ImageUrl == null) return message.Content;
            return string.IsNullOrWhiteSpace(message.Content)
                ? "📷 Hình ảnh"
                : $"📷 Hình ảnh · {message.Content}";
        }

        private static string RemoveImageMarker(string content)
        {
            var markerEnd = content.IndexOf("]]", StringComparison.Ordinal);
            return markerEnd < 0 ? content : content[(markerEnd + 2)..].TrimStart('\r', '\n', ' ');
        }

        private static bool TryGetImageFileName(string content, out string fileName)
        {
            fileName = string.Empty;
            const string prefix = "[[image:";
            if (!content.StartsWith(prefix, StringComparison.Ordinal)) return false;

            var markerEnd = content.IndexOf("]]", prefix.Length, StringComparison.Ordinal);
            if (markerEnd < 0) return false;
            var candidate = content[prefix.Length..markerEnd];
            var extension = Path.GetExtension(candidate).ToLowerInvariant();
            if (extension is not (".jpg" or ".png" or ".webp") ||
                !Guid.TryParseExact(Path.GetFileNameWithoutExtension(candidate), "N", out _))
                return false;

            fileName = candidate;
            return true;
        }
    }
}
