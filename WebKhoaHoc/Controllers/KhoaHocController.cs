using Microsoft.AspNetCore.Mvc;
using WebKhoaHoc.Data;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Models;
using Microsoft.AspNetCore.Identity; // Thêm using
using Microsoft.AspNetCore.Authorization; // Thêm using

namespace WebKhoaHoc.Controllers
{
    public class KhoaHocController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public KhoaHocController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /KhoaHoc/ChiTiet/5
        public async Task<IActionResult> ChiTiet(int id)
        {
            // Lấy khóa học kèm theo Danh mục, Giảng viên và toàn bộ Chương/Bài học
            var khoaHoc = _context.KhoaHocs
                .Include(k => k.DanhMuc)
                .Include(k => k.GiangVien)
                .Include(k => k.ChuongHocs)
                    .ThenInclude(c => c.BaiHocs)
                .FirstOrDefault(k => k.Id == id);

            if (khoaHoc == null) return NotFound();

            // Lấy danh sách đánh giá
            var danhGias = _context.DanhGias
                .Include(d => d.User)
                .Where(d => d.KhoaHocId == id && d.DaDuyet == true)
                .OrderByDescending(d => d.NgayDanhGia)
                .ToList();
            ViewBag.DanhGias = danhGias;

            // Kiểm tra xem User đã mua khóa học chưa để mở khóa form đánh giá
            bool daMua = false;
            if (User.Identity.IsAuthenticated)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    daMua = _context.DangKyKhoaHocs.Any(d => d.UserId == user.Id && d.KhoaHocId == id);
                }
            }
            ViewBag.DaMua = daMua;

            return View(khoaHoc);
        }

        // POST: Gửi đánh giá (Từ trang Chi tiết)
        [HttpPost]
        [Authorize] // Bắt buộc đăng nhập
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuiDanhGia(int khoaHocId, int soSao, string noiDung)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            // Kiểm tra xem user đã mua khóa học chưa
            var daMua = _context.DangKyKhoaHocs.Any(d => d.UserId == user.Id && d.KhoaHocId == khoaHocId);
            if (!daMua)
            {
                TempData["Error"] = "Bạn phải sở hữu khóa học mới được đánh giá!";
                return RedirectToAction("ChiTiet", new { id = khoaHocId });
            }

            var danhGia = new DanhGia
            {
                KhoaHocId = khoaHocId,
                UserId = user.Id,
                SoSao = soSao,
                NoiDung = noiDung,
                NgayDanhGia = DateTime.Now,
                DaDuyet = true
            };

            _context.DanhGias.Add(danhGia);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Cảm ơn bạn đã gửi đánh giá!";
            return RedirectToAction("ChiTiet", new { id = khoaHocId });
        }
    }
}