using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.ViewModels;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ChamSocKhachHangController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ChamSocKhachHangController(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? id)
        {
            var conversations = await _context.HoiThoais
                .Include(h => h.TinNhans)
                .OrderByDescending(h => h.TrangThai == TrangThaiHoiThoai.CanNhanVien)
                .ThenByDescending(h => h.ThoiGianCapNhat)
                .ToListAsync();

            var viewModel = new AdminSupportViewModel
            {
                Conversations = conversations.Select(MapConversation).ToList()
            };

            if (id.HasValue)
            {
                viewModel.SelectedConversation = viewModel.Conversations.FirstOrDefault(c => c.Id == id.Value);
            }

            return View(viewModel);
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
            _context.TinNhans.Add(new TinNhan
            {
                HoiThoaiId = id,
                VaiTro = VaiTroTinNhan.NhanVien,
                NoiDung = message.Trim(),
                DaGui = true,
                LoiGui = string.Empty,
                MaTinNhanNenTang = string.Empty,
                MoHinhAI = string.Empty,
                ThoiGian = DateTime.Now
            });

            await _context.SaveChangesAsync();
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
