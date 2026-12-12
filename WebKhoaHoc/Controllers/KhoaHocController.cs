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
            var khoaHoc = await _context.KhoaHocs
                .Include(k => k.DanhMuc)
                .Include(k => k.GiangVien)
                .Include(k => k.ChuongHocs)
                    .ThenInclude(c => c.BaiHocs)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (khoaHoc == null) return NotFound();

            if (!khoaHoc.TrangThai)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return NotFound();
                }

                var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
                var isEnrolled = await _context.DangKyKhoaHocs
                    .AnyAsync(enrollment => enrollment.UserId == user.Id && enrollment.KhoaHocId == id);
                if (!isAdmin && !isEnrolled)
                {
                    return NotFound();
                }
            }

            // Lấy danh sách đánh giá
            var danhGias = await _context.DanhGias
                .Include(d => d.User)
                .Where(d => d.KhoaHocId == id && d.DaDuyet && d.SoSao >= 1 && d.SoSao <= 5)
                .OrderByDescending(d => d.NgayDanhGia)
                .ToListAsync();
            ViewBag.DanhGias = danhGias;
            ViewBag.ReviewCount = danhGias.Count;
            ViewBag.AverageRating = danhGias.Count == 0
                ? 0
                : danhGias.Average(review => review.SoSao);
            ViewBag.RatingDistribution = Enumerable.Range(1, 5)
                .Reverse()
                .ToDictionary(
                    star => star,
                    star => danhGias.Count(review => review.SoSao == star));
            var binhLuans = await _context.BinhLuans
                .Include(comment => comment.User)
                .Where(comment =>
                    comment.KhoaHocId == id &&
                    comment.DaDuyet)
                .OrderByDescending(comment => comment.NgayBinhLuan)
                .ToListAsync();
            ViewBag.BinhLuans = binhLuans;
            ViewBag.CommentCount = binhLuans.Count;

            // Kiểm tra xem User đã mua khóa học chưa để mở khóa form đánh giá
            bool daMua = false;
            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    daMua = await _context.DangKyKhoaHocs.AnyAsync(d => d.UserId == user.Id && d.KhoaHocId == id);
                    ViewBag.DaDanhGia = await _context.DanhGias.AnyAsync(
                        d => d.UserId == user.Id && d.KhoaHocId == id);
                }
            }
            ViewBag.DaMua = daMua;

            return View(khoaHoc);
        }

        // POST: Gửi đánh giá (Từ trang Chi tiết)
        [HttpPost]
        [Authorize] // Bắt buộc đăng nhập
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuiDanhGia(int khoaHocId, int soSao)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            if (soSao < 1 || soSao > 5)
            {
                TempData["Error"] = "Số sao đánh giá phải từ 1 đến 5.";
                return RedirectToAction("ChiTiet", new { id = khoaHocId });
            }

            // Kiểm tra xem user đã mua khóa học chưa
            var daMua = await _context.DangKyKhoaHocs.AnyAsync(d => d.UserId == user.Id && d.KhoaHocId == khoaHocId);
            if (!daMua)
            {
                TempData["Error"] = "Bạn phải sở hữu khóa học mới được đánh giá!";
                return RedirectToAction("ChiTiet", new { id = khoaHocId });
            }

            var daDanhGia = await _context.DanhGias.AnyAsync(
                d => d.UserId == user.Id && d.KhoaHocId == khoaHocId);
            if (daDanhGia)
            {
                TempData["Error"] = "Bạn đã gửi đánh giá cho khóa học này rồi.";
                return RedirectToAction("ChiTiet", new { id = khoaHocId });
            }

            var danhGia = new DanhGia
            {
                KhoaHocId = khoaHocId,
                UserId = user.Id,
                SoSao = soSao,
                NoiDung = string.Empty,
                NgayDanhGia = DateTime.Now,
                DaDuyet = true
            };

            _context.DanhGias.Add(danhGia);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Cảm ơn bạn đã gửi đánh giá! Đánh giá của bạn đã được đăng.";
            return RedirectToAction("ChiTiet", new { id = khoaHocId });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuiBinhLuan(int khoaHocId, string noiDung, int? parentId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            var content = noiDung?.Trim() ?? string.Empty;
            if (content.Length < 5)
            {
                TempData["Error"] = "Bình luận cần ít nhất 5 ký tự.";
                return RedirectToAction("ChiTiet", new { id = khoaHocId });
            }
            if (content.Length > 1000)
            {
                TempData["Error"] = "Bình luận không được vượt quá 1000 ký tự.";
                return RedirectToAction("ChiTiet", new { id = khoaHocId });
            }

            var daMua = await _context.DangKyKhoaHocs.AnyAsync(
                enrollment => enrollment.UserId == user.Id &&
                    enrollment.KhoaHocId == khoaHocId);
            if (!daMua)
            {
                TempData["Error"] = "Bạn phải sở hữu khóa học mới được bình luận!";
                return RedirectToAction("ChiTiet", new { id = khoaHocId });
            }

            if (parentId.HasValue)
            {
                var parent = await _context.BinhLuans
                    .AsNoTracking()
                    .FirstOrDefaultAsync(comment =>
                        comment.Id == parentId.Value &&
                        comment.KhoaHocId == khoaHocId &&
                        comment.DaDuyet);
                if (parent == null)
                {
                    TempData["Error"] = "Không tìm thấy câu hỏi cần trả lời.";
                    return RedirectToAction("ChiTiet", new { id = khoaHocId });
                }
            }

            _context.BinhLuans.Add(new BinhLuan
            {
                KhoaHocId = khoaHocId,
                UserId = user.Id,
                NoiDung = content,
                ParentId = parentId,
                NgayBinhLuan = DateTime.Now,
                DaDuyet = true
            });
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã đăng bình luận. Cảm ơn bạn đã chia sẻ!";
            return RedirectToAction("ChiTiet", new { id = khoaHocId });
        }
    }
}