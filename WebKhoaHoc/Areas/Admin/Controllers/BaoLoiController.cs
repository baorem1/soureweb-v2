using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class BaoLoiController : Controller
    {
        private readonly AppDbContext _context;

        public BaoLoiController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(
            string? q,
            TrangThaiBaoLoi? trangThai,
            UuTienBaoLoi? uuTien)
        {
            var query = _context.BaoLois
                .AsNoTracking()
                .Include(report => report.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var keyword = q.Trim().ToLower();
                query = query.Where(report =>
                    report.LoaiLoi.ToLower().Contains(keyword) ||
                    report.MoTa.ToLower().Contains(keyword) ||
                    (report.User != null && report.User.HoTen.ToLower().Contains(keyword)) ||
                    (report.User != null && report.User.Email != null &&
                        report.User.Email.ToLower().Contains(keyword)));
            }
            if (trangThai.HasValue)
                query = query.Where(report => report.TrangThai == trangThai.Value);
            if (uuTien.HasValue)
                query = query.Where(report => report.UuTien == uuTien.Value);

            var reports = await query
                .OrderByDescending(report => report.UuTien)
                .ThenByDescending(report => report.NgayTao)
                .ToListAsync();

            ViewBag.Search = q;
            ViewBag.TrangThai = trangThai;
            ViewBag.UuTien = uuTien;
            ViewBag.TongBaoLoi = await _context.BaoLois.CountAsync();
            ViewBag.BaoLoiMoi = await _context.BaoLois.CountAsync(report => report.TrangThai == TrangThaiBaoLoi.Moi);
            ViewBag.BaoLoiDangXuLy = await _context.BaoLois.CountAsync(report => report.TrangThai == TrangThaiBaoLoi.DangXuLy);

            return View(reports);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhat(
            int id,
            TrangThaiBaoLoi trangThai,
            UuTienBaoLoi uuTien,
            string? phanHoi)
        {
            var report = await _context.BaoLois.FindAsync(id);
            if (report == null) return NotFound();

            report.TrangThai = trangThai;
            report.UuTien = uuTien;
            if (!string.IsNullOrWhiteSpace(phanHoi))
            {
                report.PhanHoiAdmin = phanHoi.Trim();
                if (report.TrangThai == TrangThaiBaoLoi.Moi)
                    report.TrangThai = TrangThaiBaoLoi.DaPhanHoi;
            }
            report.NgayCapNhat = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã cập nhật báo lỗi #{id:D5}.";
            return RedirectToAction(nameof(Index), new { id });
        }
    }
}
