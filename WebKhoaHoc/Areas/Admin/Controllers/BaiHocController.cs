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
    public class BaiHocController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;

        public BaiHocController(AppDbContext context, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Move(int id, int chuongId, int direction)
        {
            if (direction != -1 && direction != 1)
                return BadRequest();

            var baiHocs = await _context.BaiHocs
                .Where(b => b.ChuongHocId == chuongId)
                .OrderBy(b => b.ThuTu)
                .ThenBy(b => b.Id)
                .ToListAsync();
            var currentIndex = baiHocs.FindIndex(b => b.Id == id);
            var targetIndex = currentIndex + direction;

            if (currentIndex < 0 || targetIndex < 0 || targetIndex >= baiHocs.Count)
                return RedirectToAction("Index", new { chuongId });

            (baiHocs[currentIndex].ThuTu, baiHocs[targetIndex].ThuTu) =
                (baiHocs[targetIndex].ThuTu, baiHocs[currentIndex].ThuTu);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index", new { chuongId });
        }

        // POST: Thêm Bài học mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(UploadFileValidator.MaxVideoSize + 128 * 1024)]
        public async Task<IActionResult> Create(int chuongId, string tieuDe, string? videoUrl, string? noiDung, int thoiLuong, bool hocThu, IFormFile? fileTaiLieu, IFormFile? fileVideo)
        {
            var documentUpload = fileTaiLieu == null ? null : await UploadFileValidator.ValidateDocumentAsync(fileTaiLieu);
            if (documentUpload != null && !documentUpload.IsValid)
            {
                TempData["Error"] = documentUpload.Error;
                return RedirectToAction("Index", new { chuongId });
            }

            var videoUpload = fileVideo == null ? null : await UploadFileValidator.ValidateVideoAsync(fileVideo);
            if (videoUpload != null && !videoUpload.IsValid)
            {
                TempData["Error"] = videoUpload.Error;
                return RedirectToAction("Index", new { chuongId });
            }

            if (string.IsNullOrEmpty(tieuDe))
            {
                TempData["Error"] = "Tiêu đề bài học không được để trống!";
                return RedirectToAction("Index", new { chuongId = chuongId });
            }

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

            if (fileVideo != null && videoUpload != null)
            {
                var fileName = await UploadFileValidator.SaveVideoAsync(
                    fileVideo,
                    GetProtectedVideoDirectory(),
                    videoUpload.Extension);
                baiHoc.VideoUrl = "/protected-videos/" + fileName;
            }

            _context.BaiHocs.Add(baiHoc);
            await _context.SaveChangesAsync();

            // Upload tài liệu nếu có
            if (documentUpload != null)
            {
                var fileName = await UploadFileValidator.SaveAsync(
                    documentUpload, Path.Combine(_hostEnvironment.WebRootPath, "uploads", "tailieu"));
                var filePath = "/uploads/tailieu/" + fileName;
                _context.TaiLieus.Add(new TaiLieu { BaiHocId = baiHoc.Id, TenFile = fileTaiLieu!.FileName, DuongDan = filePath });
                await _context.SaveChangesAsync();
            }

            // Cập nhật tổng thời lượng khóa học
            await UpdateKhoaHocThoiLuong(chuongId);

            TempData["Success"] = "Đã thêm bài học mới!";
            return RedirectToAction("Index", new { chuongId = chuongId });
        }

        // POST: Cập nhật Bài học (SỬA)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(UploadFileValidator.MaxVideoSize + 128 * 1024)]
        public async Task<IActionResult> Edit(int id, int chuongId, string tieuDe, string? videoUrl, string? noiDung, int thoiLuong, bool hocThu, IFormFile? fileTaiLieuMoi, IFormFile? fileVideoMoi)
        {
            var documentUpload = fileTaiLieuMoi == null ? null : await UploadFileValidator.ValidateDocumentAsync(fileTaiLieuMoi);
            if (documentUpload != null && !documentUpload.IsValid)
            {
                TempData["Error"] = documentUpload.Error;
                return RedirectToAction("Index", new { chuongId });
            }

            var videoUpload = fileVideoMoi == null ? null : await UploadFileValidator.ValidateVideoAsync(fileVideoMoi);
            if (videoUpload != null && !videoUpload.IsValid)
            {
                TempData["Error"] = videoUpload.Error;
                return RedirectToAction("Index", new { chuongId });
            }

            var baiHoc = await _context.BaiHocs.Include(b => b.TaiLieus).FirstOrDefaultAsync(b => b.Id == id);
            if (baiHoc != null)
            {
                baiHoc.TieuDe = tieuDe;
                baiHoc.VideoUrl = videoUrl;
                baiHoc.NoiDung = noiDung;
                baiHoc.ThoiLuong = thoiLuong;
                baiHoc.HocThu = hocThu; // CẬP NHẬT TRẠNG THÁI HỌC THỬ

                if (fileVideoMoi != null && videoUpload != null)
                {
                    DeleteLocalVideo(baiHoc.VideoUrl);
                    var fileName = await UploadFileValidator.SaveVideoAsync(
                        fileVideoMoi,
                        GetProtectedVideoDirectory(),
                        videoUpload.Extension);
                    baiHoc.VideoUrl = "/protected-videos/" + fileName;
                }

                // Nếu có upload tài liệu mới thì thay thế tài liệu cũ
                if (documentUpload != null)
                {
                    var fileName = await UploadFileValidator.SaveAsync(
                        documentUpload, Path.Combine(_hostEnvironment.WebRootPath, "uploads", "tailieu"));
                    var filePath = "/uploads/tailieu/" + fileName;
                    if (baiHoc.TaiLieus.Any())
                    {
                        _context.TaiLieus.RemoveRange(baiHoc.TaiLieus);
                    }
                    _context.TaiLieus.Add(new TaiLieu { BaiHocId = baiHoc.Id, TenFile = fileTaiLieuMoi!.FileName, DuongDan = filePath });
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

        private void DeleteLocalVideo(string? videoUrl)
        {
            if (string.IsNullOrWhiteSpace(videoUrl))
                return;

            string? filePath = null;
            if (videoUrl.StartsWith("/protected-videos/", StringComparison.OrdinalIgnoreCase))
            {
                filePath = Path.Combine(GetProtectedVideoDirectory(), Path.GetFileName(videoUrl));
            }
            else if (videoUrl.StartsWith("/uploads/khoahoc/videos/", StringComparison.OrdinalIgnoreCase))
            {
                filePath = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "khoahoc", "videos", Path.GetFileName(videoUrl));
            }

            if (filePath != null && System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);
        }

        private string GetProtectedVideoDirectory() =>
            Path.Combine(_hostEnvironment.ContentRootPath, "App_Data", "khoahoc", "videos");
    }
}