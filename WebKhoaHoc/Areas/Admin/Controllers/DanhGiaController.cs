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

        public async Task<IActionResult> Index(bool? daDuyet)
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

            ViewBag.DaDuyet = daDuyet;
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
                return NotFound();
            }

            review.DaDuyet = !review.DaDuyet;
            await _context.SaveChangesAsync();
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
                return NotFound();
            }

            _context.DanhGias.Remove(review);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã xóa đánh giá.";

            return RedirectToAction(nameof(Index), new { daDuyet });
        }
    }
}
