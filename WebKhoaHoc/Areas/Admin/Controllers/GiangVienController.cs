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
                TempData["Error"] = imageUpload.Error;
                return RedirectToAction("Index");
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
                    return RedirectToAction("Index");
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

            return RedirectToAction("Index");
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
                TempData["Error"] = imageUpload.Error;
                return RedirectToAction("Index");
            }

            var gv = await _context.GiangViens.FindAsync(id);
            if (gv != null)
            {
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
            }
            return RedirectToAction("Index");
        }

        // 3. Xóa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var gv = _context.GiangViens.Find(id);
            if (gv != null)
            {
                _context.GiangViens.Remove(gv);
                _context.SaveChanges();
                TempData["Success"] = "Đã xóa giảng viên!";
            }
            return RedirectToAction("Index");
        }
    }
}