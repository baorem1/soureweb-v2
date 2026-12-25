using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Helpers;
using WebKhoaHoc.Models;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class BaoLoiController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ThongBaoService _thongBaoService;

        public BaoLoiController(AppDbContext context, ThongBaoService thongBaoService)
        {
            _context = context;
            _thongBaoService = thongBaoService;
        }

        public async Task<IActionResult> Index(
            string? q,
            TrangThaiBaoLoi? trangThai,
            bool showClosed = false)
        {
            var query = _context.BaoLois
                .AsNoTracking()
                .Include(report => report.User)
                .AsQueryable();

            query = showClosed
                ? query.Where(report => report.TrangThai == TrangThaiBaoLoi.DaDong)
                : query.Where(report => report.TrangThai != TrangThaiBaoLoi.DaDong);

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
            {
                query = trangThai.Value == TrangThaiBaoLoi.DangXuLy
                    ? query.Where(report =>
                        report.TrangThai == TrangThaiBaoLoi.Moi ||
                        report.TrangThai == TrangThaiBaoLoi.DangXuLy)
                    : query.Where(report => report.TrangThai == trangThai.Value);
            }

            var reports = await query
                .OrderByDescending(report => report.NgayTao)
                .ToListAsync();

            ViewBag.Search = q;
            ViewBag.TrangThai = trangThai;
            ViewBag.ShowClosed = showClosed;
            ViewBag.BaoLoiDangTheoDoi = await _context.BaoLois.CountAsync(report =>
                report.TrangThai != TrangThaiBaoLoi.DaDong);
            ViewBag.BaoLoiDangXuLy = await _context.BaoLois.CountAsync(report =>
                report.TrangThai == TrangThaiBaoLoi.Moi ||
                report.TrangThai == TrangThaiBaoLoi.DangXuLy);
            ViewBag.BaoLoiDaXuLy = await _context.BaoLois.CountAsync(report =>
                report.TrangThai == TrangThaiBaoLoi.DaPhanHoi);
            ViewBag.BaoLoiDaDong = await _context.BaoLois.CountAsync(report =>
                report.TrangThai == TrangThaiBaoLoi.DaDong);

            return View(reports);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhat(
            int id,
            TrangThaiBaoLoi trangThai,
            string? phanHoi,
            bool showClosed = false)
        {
            var report = await _context.BaoLois.FindAsync(id);
            if (report == null)
            {
                if (this.IsAdminAjaxRequest())
                    return NotFound(new { message = "Không tìm thấy báo lỗi này." });
                TempData["Error"] = "Không tìm thấy báo lỗi này.";
                return RedirectToAction(nameof(Index), new { showClosed });
            }

            var previousReply = report.PhanHoiAdmin;
            report.TrangThai = trangThai;
            if (!string.IsNullOrWhiteSpace(phanHoi))
            {
                report.PhanHoiAdmin = phanHoi.Trim();
            }
            report.NgayCapNhat = DateTime.Now;
            if (report.UserId != null &&
                !string.IsNullOrWhiteSpace(report.PhanHoiAdmin) &&
                !string.Equals(previousReply, report.PhanHoiAdmin, StringComparison.Ordinal))
            {
                var replyPreview = report.PhanHoiAdmin.Length <= 400
                    ? report.PhanHoiAdmin
                    : report.PhanHoiAdmin[..400] + "...";
                await _thongBaoService.AddIfMissingAsync(
                    report.UserId,
                    LoaiThongBao.PhanHoiHoTro,
                    "Bạn có phản hồi hỗ trợ mới",
                    $"Phiếu #{report.Id:D5}: {replyPreview}",
                    "/Profile/BaoLoiCuaToi",
                    $"support-reply:{report.Id}:{report.NgayCapNhat.Ticks}",
                    report.Id,
                    HttpContext.RequestAborted);
            }
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã cập nhật báo lỗi #{id:D5}.";
            return this.RedirectOrJson(nameof(Index), new { showClosed });
        }
    }
}
