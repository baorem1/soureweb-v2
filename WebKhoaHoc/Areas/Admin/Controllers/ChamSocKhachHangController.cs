using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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

        public ChamSocKhachHangController(AppDbContext context)
        {
            _context = context;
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

        private static SupportConversationViewModel MapConversation(HoiThoai conversation)
        {
            var messages = conversation.TinNhans
                .OrderBy(m => m.ThoiGian)
                .Select(m => new SupportMessageViewModel
                {
                    Id = m.Id,
                    SenderRole = m.VaiTro,
                    Content = m.NoiDung,
                    SentAt = m.ThoiGian,
                    SentSuccessfully = m.DaGui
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
                LastMessage = messages.LastOrDefault()?.Content ?? "Chưa có tin nhắn",
                Messages = messages
            };
        }
    }
}
