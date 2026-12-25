using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebKhoaHoc.Models;
using WebKhoaHoc.Helpers;
using WebKhoaHoc.Services;
using WebKhoaHoc.Data;
using Microsoft.EntityFrameworkCore;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ChungChiController : Controller
    {
        private readonly IChungChiService _chungChiService;
        private readonly AppDbContext _context;

        public ChungChiController(IChungChiService chungChiService, AppDbContext context)
        {
            _chungChiService = chungChiService;
            _context = context;
        }

        // GET: /Admin/ChungChi
        public async Task<IActionResult> Index(string? q, TrangThaiChungChi? trangThai, int page = 1)
        {
            const int pageSize = 15;
            page = Math.Max(1, page);

            var (items, totalCount) = await _chungChiService.LayDanhSachAdminAsync(q, trangThai, page, pageSize);

            ViewBag.Search = q;
            ViewBag.TrangThai = trangThai;
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalCount / pageSize);
            ViewBag.TongChungChi = await _context.ChungChis.CountAsync();
            ViewBag.TongChungChiHieuLuc = await _context.ChungChis
                .CountAsync(certificate => certificate.TrangThai == TrangThaiChungChi.HieuLuc);

            return View(items);
        }

        // POST: /Admin/ChungChi/ThuHoi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThuHoi(int id, string lyDo, string? returnUrl)
        {
            if (string.IsNullOrWhiteSpace(lyDo))
            {
                if (this.IsAdminAjaxRequest())
                    return BadRequest(new { message = "Vui lòng nhập lý do thu hồi chứng nhận." });
                TempData["Error"] = "Vui lòng nhập lý do thu hồi chứng nhận.";
                return RedirectBack(returnUrl);
            }

            var success = await _chungChiService.ThuHoiChungChiAsync(id, lyDo);
            if (success)
            {
                TempData["Success"] = "Đã thu hồi chứng nhận thành công.";
            }
            else
            {
                if (this.IsAdminAjaxRequest())
                    return NotFound(new { message = "Không tìm thấy chứng nhận để thu hồi." });
                TempData["Error"] = "Không tìm thấy chứng nhận để thu hồi.";
            }

            return RedirectBack(returnUrl);
        }

        // POST: /Admin/ChungChi/KhoiPhuc
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KhoiPhuc(int id, string? returnUrl)
        {
            var success = await _chungChiService.KhoiPhucChungChiAsync(id);
            if (success)
            {
                TempData["Success"] = "Đã khôi phục hiệu lực chứng nhận.";
            }
            else
            {
                if (this.IsAdminAjaxRequest())
                    return NotFound(new { message = "Không tìm thấy chứng nhận để khôi phục." });
                TempData["Error"] = "Không tìm thấy chứng nhận để khôi phục.";
            }

            return RedirectBack(returnUrl);
        }

        // POST: /Admin/ChungChi/CapBoSung (T147)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapBoSung()
        {
            var count = await _chungChiService.CapBoSungChungChiAsync();
            if (count > 0)
            {
                TempData["Success"] = $"Đã cấp bổ sung thành công {count} chứng nhận cho các học viên đã hoàn thành 100%!";
            }
            else
            {
                TempData["Info"] = "Không có học viên mới nào đủ điều kiện 100% chưa được cấp chứng chỉ.";
            }

            return this.RedirectOrJson(nameof(Index));
        }

        private IActionResult RedirectBack(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                if (this.IsAdminAjaxRequest())
                    return Json(new { redirectUrl = returnUrl });
                return Redirect(returnUrl);
            }
            return this.RedirectOrJson(nameof(Index));
        }
    }
}

