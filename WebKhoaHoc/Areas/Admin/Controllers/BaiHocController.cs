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
    public class BaiHocController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;

        public BaiHocController(AppDbContext context, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
        }

        // Hàm Upload File Tài Liệu
        private async Task<string?> UploadTaiLieu(IFormFile? file)
        {
            if (file != null && file.Length > 0)
            {
                string uploadDir = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "tailieu");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                string filePath = Path.Combine(uploadDir, fileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }
                return "/uploads/tailieu/" + fileName;
            }
            return null;
        }

        // GET: Hiển thị danh sách Bài học của một Chương
        public IActionResult Index(int chuongId)
        {
            var chuong = _context.ChuongHocs
                .Include(c => c.KhoaHoc)
                .FirstOrDefault(c => c.Id == chuongId);

            if (chuong == null) return NotFound();

            ViewBag.Chuong = chuong;
            ViewBag.KhoaHocId = chuong.KhoaHocId;

            var dsBaiHoc = _context.BaiHocs
                .Include(b => b.TaiLieus)
                .Where(b => b.ChuongHocId == chuongId)
                .OrderBy(b => b.ThuTu)
                .ToList();

            return View(dsBaiHoc);
        }

        // POST: Thêm Bài học mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int chuongId, string tieuDe, string videoUrl, string noiDung, int thoiLuong, bool hocThu, IFormFile? fileTaiLieu)
        {
            if (string.IsNullOrEmpty(tieuDe))
            {
                TempData["Error"] = "Tiêu đề bài học không được để trống!";
                return RedirectToAction("Index", new { chuongId = chuongId });
            }

            if (string.IsNullOrEmpty(noiDung)) noiDung = " ";

            var baiHoc = new BaiHoc
            {
                ChuongHocId = chuongId,
                TieuDe = tieuDe,
                VideoUrl = videoUrl,
                NoiDung = noiDung,
                ThoiLuong = thoiLuong,
                HocThu = hocThu, // LƯU TRẠNG THÁI HỌC THỬ
                ThuTu = _context.BaiHocs.Count(b => b.ChuongHocId == chuongId) + 1
            };

            _context.BaiHocs.Add(baiHoc);
            await _context.SaveChangesAsync();

            // Upload tài liệu nếu có
            if (fileTaiLieu != null)
            {
                string? filePath = await UploadTaiLieu(fileTaiLieu);
                if (filePath != null)
                {
                    _context.TaiLieus.Add(new TaiLieu { BaiHocId = baiHoc.Id, TenFile = fileTaiLieu.FileName, DuongDan = filePath });
                    await _context.SaveChangesAsync();
                }
            }

            // Cập nhật tổng thời lượng khóa học
            await UpdateKhoaHocThoiLuong(chuongId);

            TempData["Success"] = "Đã thêm bài học mới!";
            return RedirectToAction("Index", new { chuongId = chuongId });
        }

        // POST: Cập nhật Bài học (SỬA)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, int chuongId, string tieuDe, string videoUrl, string noiDung, int thoiLuong, bool hocThu, IFormFile? fileTaiLieuMoi)
        {
            var baiHoc = await _context.BaiHocs.Include(b => b.TaiLieus).FirstOrDefaultAsync(b => b.Id == id);
            if (baiHoc != null)
            {
                baiHoc.TieuDe = tieuDe;
                baiHoc.VideoUrl = videoUrl;
                baiHoc.NoiDung = string.IsNullOrEmpty(noiDung) ? " " : noiDung;
                baiHoc.ThoiLuong = thoiLuong;
                baiHoc.HocThu = hocThu; // CẬP NHẬT TRẠNG THÁI HỌC THỬ

                // Nếu có upload tài liệu mới thì thay thế tài liệu cũ
                if (fileTaiLieuMoi != null)
                {
                    string? filePath = await UploadTaiLieu(fileTaiLieuMoi);
                    if (filePath != null)
                    {
                        // Xóa tài liệu cũ (nếu có)
                        if (baiHoc.TaiLieus.Any())
                        {
                            _context.TaiLieus.RemoveRange(baiHoc.TaiLieus);
                        }
                        // Thêm tài liệu mới
                        _context.TaiLieus.Add(new TaiLieu { BaiHocId = baiHoc.Id, TenFile = fileTaiLieuMoi.FileName, DuongDan = filePath });
                    }
                }

                await _context.SaveChangesAsync();
                await UpdateKhoaHocThoiLuong(chuongId);

                TempData["Success"] = "Đã cập nhật bài học!";
            }
            return RedirectToAction("Index", new { chuongId = chuongId });
        }

        // POST: Xóa Bài học
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, int chuongId)
        {
            var baiHoc = await _context.BaiHocs.Include(b => b.TaiLieus).FirstOrDefaultAsync(b => b.Id == id);
            if (baiHoc != null)
            {
                if (baiHoc.TaiLieus.Any())
                {
                    _context.TaiLieus.RemoveRange(baiHoc.TaiLieus);
                }
                _context.BaiHocs.Remove(baiHoc);
                await _context.SaveChangesAsync();

                await UpdateKhoaHocThoiLuong(chuongId);
                TempData["Success"] = "Đã xóa bài học!";
            }
            return RedirectToAction("Index", new { chuongId = chuongId });
        }

        // Hàm phụ trợ cập nhật tổng thời lượng
        private async Task UpdateKhoaHocThoiLuong(int chuongId)
        {
            var chuong = await _context.ChuongHocs.FindAsync(chuongId);
            if (chuong != null)
            {
                var khoaHoc = await _context.KhoaHocs.FindAsync(chuong.KhoaHocId);
                if (khoaHoc != null)
                {
                    khoaHoc.ThoiLuong = _context.BaiHocs
                        .Where(b => b.ChuongHoc.KhoaHocId == khoaHoc.Id)
                        .Sum(b => b.ThoiLuong);
                    await _context.SaveChangesAsync();
                }
            }
        }
    }
}