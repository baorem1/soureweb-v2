using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DanhGiaController : Controller
    {
        private readonly AppDbContext _context;

        public DanhGiaController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(bool? daDuyet, string? q, int? khoaHocId, int? soSao)
        {
            var query = _context.DanhGias
                .AsNoTracking()
                .Include(review => review.User)
                .Include(review => review.KhoaHoc)
                .AsQueryable();

            if (daDuyet.HasValue)
            {
                query = query.Where(review => review.DaDuyet == daDuyet.Value);
            }
            if (khoaHocId.HasValue)
                query = query.Where(review => review.KhoaHocId == khoaHocId.Value);
            if (soSao is >= 1 and <= 5)
                query = query.Where(review => review.SoSao == soSao.Value);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var keyword = q.Trim().ToLower();
                query = query.Where(review =>
                    (review.NoiDung != null && review.NoiDung.ToLower().Contains(keyword)) ||
                    review.KhoaHoc.TenKhoaHoc.ToLower().Contains(keyword) ||
                    review.User.HoTen.ToLower().Contains(keyword) ||
                    review.User.Email.ToLower().Contains(keyword));
            }

            ViewBag.DaDuyet = daDuyet;
            ViewBag.Search = q;
            ViewBag.KhoaHocId = khoaHocId;
            ViewBag.SoSao = soSao;
            ViewBag.KhoaHocs = await _context.KhoaHocs
                .AsNoTracking()
                .OrderBy(course => course.TenKhoaHoc)
                .ToListAsync();
            ViewBag.TongDanhGia = await _context.DanhGias.CountAsync();
            ViewBag.TongDanhGiaHienThi = await _context.DanhGias.CountAsync(review => review.DaDuyet);
            var reviews = await query
                .OrderByDescending(review => review.NgayDanhGia)
                .Take(200)
                .ToListAsync();

            return View(reviews);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleVisibility(int id, bool? daDuyet)
        {
            var review = await _context.DanhGias.FindAsync(id);
            if (review == null)
            {
                if (IsAjaxRequest())
                    return NotFound(new { message = "Không tìm thấy đánh giá." });
                return NotFound();
            }

            review.DaDuyet = !review.DaDuyet;
            await _context.SaveChangesAsync();

            if (IsAjaxRequest())
            {
                return Json(new
                {
                    id = review.Id,
                    isVisible = review.DaDuyet,
                    totalCount = await _context.DanhGias.CountAsync(),
                    visibleCount = await _context.DanhGias.CountAsync(item => item.DaDuyet)
                });
            }

            TempData["Success"] = review.DaDuyet
                ? "Đánh giá đã được hiển thị."
                : "Đánh giá đã được ẩn.";
            return RedirectToAction(nameof(Index), new { daDuyet });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, bool? daDuyet)
        {
            var review = await _context.DanhGias.FindAsync(id);
            if (review == null)
            {
                if (IsAjaxRequest())
                    return NotFound(new { message = "Không tìm thấy đánh giá." });
                return NotFound();
            }

            _context.DanhGias.Remove(review);
            await _context.SaveChangesAsync();

            if (IsAjaxRequest())
            {
                return Json(new
                {
                    id,
                    totalCount = await _context.DanhGias.CountAsync(),
                    visibleCount = await _context.DanhGias.CountAsync(item => item.DaDuyet)
                });
            }

            TempData["Success"] = "Đã xóa đánh giá.";
            return RedirectToAction(nameof(Index), new { daDuyet });
        }

        private bool IsAjaxRequest() =>
            string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
    }
}
