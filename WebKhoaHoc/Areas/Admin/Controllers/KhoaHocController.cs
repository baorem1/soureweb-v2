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
    public class KhoaHocController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;

        public KhoaHocController(AppDbContext context, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
        }

        // Hàm Upload Ảnh dùng chung
        private async Task<string?> UploadImage(IFormFile? file)
        {
            if (file != null && file.Length > 0)
            {
                string uploadDir = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "khoahoc");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                string filePath = Path.Combine(uploadDir, fileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }
                return "/uploads/khoahoc/" + fileName;
            }
            return null;
        }

        // 1. Hiển thị danh sách (Lấy kèm Chương, Bài học, Tài liệu để làm Popup)
        public IActionResult Index()
        {
            var list = _context.KhoaHocs
                .Include(k => k.DanhMuc)
                .Include(k => k.GiangVien)
                .Include(k => k.ChuongHocs)
                    .ThenInclude(c => c.BaiHocs)
                        .ThenInclude(b => b.TaiLieus)
                .OrderByDescending(k => k.Id)
                .ToList();
            return View(list);
        }

        // 2. GET: Thêm mới
        public IActionResult Create()
        {
            return View();
        }

        // 3. POST: Xử lý Thêm mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(KhoaHoc model, IFormFile? fileAnhBia)
        {
            if (string.IsNullOrWhiteSpace(model.Slug))
            {
                ModelState.Remove(nameof(model.Slug));
                model.Slug = CreateSlug(model.TenKhoaHoc);
            }

            if (string.IsNullOrWhiteSpace(model.MoTaNgan))
            {
                ModelState.Remove(nameof(model.MoTaNgan));
                model.MoTaNgan = string.Empty;
            }

            // Bỏ qua lỗi các trường liên kết
            ModelState.Remove("DanhMuc");
            ModelState.Remove("GiangVien");
            ModelState.Remove("ChuongHocs");
            ModelState.Remove("ChiTietDonHangs");
            ModelState.Remove("DangKyKhoaHocs");
            ModelState.Remove("DanhGias");
            ModelState.Remove("GioHangChiTiets");
            ModelState.Remove("KienThucAIs");
            ModelState.Remove("AnhBia");
            ModelState.Remove("MoTaChiTiet");
            model.MoTaChiTiet ??= string.Empty;

            if (ModelState.IsValid)
            {
                // Xử lý logic Miễn phí
                model.LaMienPhi = Request.Form["LaMienPhi"].ToString().ToLower() == "true";
                if (model.LaMienPhi)
                {
                    model.GiaGoc = 0;
                    model.GiaKhuyenMai = 0;
                }

                if (fileAnhBia != null) model.AnhBia = await UploadImage(fileAnhBia);

                _context.KhoaHocs.Add(model);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Thêm khóa học thành công!";
                return RedirectToAction("Index");
            }

            var errors = string.Join("<br>", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            TempData["Error"] = "Lỗi: " + errors;
            return View(model);
        }

        // 4. GET: Hiển thị form Sửa
        public IActionResult Edit(int id)
        {
            var kh = _context.KhoaHocs.Find(id);
            if (kh == null) return NotFound();
            return View(kh);
        }

        // 5. POST: Xử lý Sửa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(KhoaHoc model, IFormFile? fileAnhBia)
        {
            if (string.IsNullOrWhiteSpace(model.Slug))
            {
                ModelState.Remove(nameof(model.Slug));
                model.Slug = CreateSlug(model.TenKhoaHoc);
            }

            if (string.IsNullOrWhiteSpace(model.MoTaNgan))
            {
                ModelState.Remove(nameof(model.MoTaNgan));
                model.MoTaNgan = string.Empty;
            }

            ModelState.Remove("DanhMuc");
            ModelState.Remove("GiangVien");
            ModelState.Remove("ChuongHocs");
            ModelState.Remove("ChiTietDonHangs");
            ModelState.Remove("DangKyKhoaHocs");
            ModelState.Remove("DanhGias");
            ModelState.Remove("GioHangChiTiets");
            ModelState.Remove("KienThucAIs");
            ModelState.Remove("AnhBia");
            ModelState.Remove("MoTaChiTiet");
            model.MoTaChiTiet ??= string.Empty;

            if (ModelState.IsValid)
            {
                var kh = await _context.KhoaHocs.FindAsync(model.Id);
                if (kh != null)
                {
                    // Xử lý logic Miễn phí
                    model.LaMienPhi = Request.Form["LaMienPhi"].ToString().ToLower() == "true";
                    if (model.LaMienPhi)
                    {
                        model.GiaGoc = 0;
                        model.GiaKhuyenMai = 0;
                    }

                    kh.TenKhoaHoc = model.TenKhoaHoc;
                    kh.Slug = model.Slug;
                    kh.MoTaNgan = model.MoTaNgan;
                    kh.MoTaChiTiet = model.MoTaChiTiet;
                    kh.ThoiLuong = model.ThoiLuong;
                    kh.GiaGoc = model.GiaGoc;
                    kh.GiaKhuyenMai = model.GiaKhuyenMai;
                    kh.LaMienPhi = model.LaMienPhi; // Lưu trạng thái miễn phí
                    kh.DanhMucId = model.DanhMucId;
                    kh.GiangVienId = model.GiangVienId;
                    kh.CapDo = model.CapDo;
                    kh.TrangThai = model.TrangThai;

                    if (fileAnhBia != null) kh.AnhBia = await UploadImage(fileAnhBia);

                    _context.SaveChanges();
                    TempData["Success"] = "Cập nhật khóa học thành công!";
                    return RedirectToAction("Index");
                }
            }

            var errors = string.Join("<br>", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            TempData["Error"] = "Lỗi: " + errors;
            return View(model);
        }

        // 6. POST: Xử lý Xóa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var kh = _context.KhoaHocs.Find(id);
            if (kh != null)
            {
                _context.KhoaHocs.Remove(kh);
                _context.SaveChanges();
                TempData["Success"] = "Đã xóa khóa học thành công!";
            }
            return RedirectToAction("Index");
        }

        private static string CreateSlug(string? title) =>
            string.IsNullOrWhiteSpace(title)
                ? string.Empty
                : title.Trim().ToLowerInvariant().Replace(" ", "-").Replace("đ", "d");
    }
}