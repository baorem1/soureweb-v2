using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Helpers;
using WebKhoaHoc.Models;
using System.IO;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class GiangVienController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;

        public GiangVienController(AppDbContext context, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
        }

        public IActionResult Index()
        {
            var instructors = _context.GiangViens.ToList();
            ViewBag.TongGiangVien = instructors.Count;
            return View(instructors);
        }

        // 1. Thêm mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(UploadFileValidator.MaxImageSize + 128 * 1024)]
        public async Task<IActionResult> Create(GiangVien model, IFormFile? fileAnh)
        {
            var imageUpload = fileAnh == null ? null : await UploadFileValidator.ValidateImageAsync(fileAnh);
            if (imageUpload != null && !imageUpload.IsValid)
            {
                return this.ErrorOrRedirect(imageUpload.Error ?? "Ảnh đại diện không hợp lệ.", nameof(Index));
            }

            // Bỏ qua kiểm tra liên kết KhoaHocs để tránh lỗi
            ModelState.Remove("KhoaHocs");
            if (string.IsNullOrWhiteSpace(model.MoTa))
            {
                ModelState.Remove(nameof(model.MoTa));
                model.MoTa = string.Empty;
            }
            if (string.IsNullOrWhiteSpace(model.Email))
            {
                ModelState.Remove(nameof(model.Email));
                model.Email = string.Empty;
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Lưu ảnh nếu có
                    if (imageUpload != null)
                    {
                        var fileName = await UploadFileValidator.SaveAsync(
                            imageUpload, Path.Combine(_hostEnvironment.WebRootPath, "uploads", "giangvien"));
                        model.AnhDaiDien = "/uploads/giangvien/" + fileName;
                    }

                    _context.GiangViens.Add(model);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Thêm giảng viên thành công!";
                    return this.RedirectOrJson(nameof(Index));
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Lỗi lưu Database: " + ex.Message;
                }
            }
            else
            {
                // In ra lỗi nếu dữ liệu không hợp lệ
                var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                TempData["Error"] = "Lỗi dữ liệu: " + errors;
            }

            return this.ErrorOrRedirect(
                TempData["Error"]?.ToString() ?? "Không thể thêm giảng viên.",
                nameof(Index));
        }

        // 2. Cập nhật
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(UploadFileValidator.MaxImageSize + 128 * 1024)]
        public async Task<IActionResult> Edit(
            int id,
            string HoTen,
            string? Email,
            string? MoTa,
            string? SoDienThoai,
            string? LinkMangXaHoi,
            IFormFile? fileAnh)
        {
            var imageUpload = fileAnh == null ? null : await UploadFileValidator.ValidateImageAsync(fileAnh);
            if (imageUpload != null && !imageUpload.IsValid)
            {
                return this.ErrorOrRedirect(imageUpload.Error ?? "Ảnh đại diện không hợp lệ.", nameof(Index));
            }

            var gv = await _context.GiangViens.FindAsync(id);
            if (gv == null)
                return this.ErrorOrRedirect(
                    "Không tìm thấy giảng viên này.",
                    nameof(Index),
                    statusCode: StatusCodes.Status404NotFound);

            gv.HoTen = HoTen;
            gv.Email = Email ?? string.Empty;
            gv.MoTa = MoTa ?? string.Empty;
            gv.SoDienThoai = string.IsNullOrWhiteSpace(SoDienThoai) ? null : SoDienThoai.Trim();
            gv.LinkMangXaHoi = string.IsNullOrWhiteSpace(LinkMangXaHoi) ? null : LinkMangXaHoi.Trim();

            if (imageUpload != null)
            {
                var fileName = await UploadFileValidator.SaveAsync(
                    imageUpload, Path.Combine(_hostEnvironment.WebRootPath, "uploads", "giangvien"));
                gv.AnhDaiDien = "/uploads/giangvien/" + fileName;
            }

            _context.SaveChanges();
            TempData["Success"] = "Cập nhật giảng viên thành công!";
            return this.RedirectOrJson(nameof(Index));
        }

        // 3. Xóa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var gv = await _context.GiangViens.FindAsync(id);
            if (gv == null)
            {
                if (IsAjaxRequest())
                    return NotFound(new { message = "Không tìm thấy giảng viên này." });
                TempData["Error"] = "Không tìm thấy giảng viên này.";
                return RedirectToAction(nameof(Index));
            }

            var courseCount = await _context.KhoaHocs.CountAsync(course => course.GiangVienId == id);
            if (courseCount > 0)
            {
                var blockMessage = $"Không thể xóa giảng viên này vì đang phụ trách {courseCount} khóa học. Hãy chuyển các khóa học sang giảng viên khác trước khi xóa.";
                if (IsAjaxRequest())
                    return Conflict(new { message = blockMessage });

                TempData["Error"] = blockMessage;
                return RedirectToAction(nameof(Index));
            }

            _context.GiangViens.Remove(gv);
            await _context.SaveChangesAsync();
            var message = "Đã xóa giảng viên!";
            if (IsAjaxRequest())
                return Json(new { id = gv.Id, message });

            TempData["Success"] = message;
            return RedirectToAction("Index");
        }

        private bool IsAjaxRequest() =>
            string.Equals(
                Request.Headers["X-Requested-With"],
                "XMLHttpRequest",
                StringComparison.OrdinalIgnoreCase);
    }
}