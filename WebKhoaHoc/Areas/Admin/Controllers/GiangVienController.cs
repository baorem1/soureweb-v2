using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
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
            return View(_context.GiangViens.ToList());
        }

        // Hàm upload ảnh
        private async Task<string?> UploadImage(IFormFile? file)
        {
            if (file != null && file.Length > 0)
            {
                string uploadDir = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "giangvien");
                if (!Directory.Exists(uploadDir))
                {
                    Directory.CreateDirectory(uploadDir);
                }

                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                string filePath = Path.Combine(uploadDir, fileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }

                return "/uploads/giangvien/" + fileName;
            }
            return null;
        }

        // 1. Thêm mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(GiangVien model, IFormFile? fileAnh)
        {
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
                    model.AnhDaiDien = await UploadImage(fileAnh);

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
                var errors = string.Join("<br>", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                TempData["Error"] = "Lỗi dữ liệu: " + errors;
            }

            return RedirectToAction("Index");
        }

        // 2. Cập nhật
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string HoTen, string? Email, string? MoTa, IFormFile? fileAnh)
        {
            var gv = await _context.GiangViens.FindAsync(id);
            if (gv != null)
            {
                gv.HoTen = HoTen;
                gv.Email = Email ?? string.Empty;
                gv.MoTa = MoTa ?? string.Empty;

                if (fileAnh != null)
                {
                    gv.AnhDaiDien = await UploadImage(fileAnh);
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