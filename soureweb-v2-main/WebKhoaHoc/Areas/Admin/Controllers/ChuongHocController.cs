using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ChuongHocController : Controller
    {
        private readonly AppDbContext _context;

        public ChuongHocController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Hiển thị danh sách chương của 1 khóa học
        public IActionResult Index(int khoaHocId)
        {
            var khoaHoc = _context.KhoaHocs.Find(khoaHocId);
            if (khoaHoc == null) return NotFound();

            ViewBag.KhoaHoc = khoaHoc;

            // Lấy danh sách chương kèm theo danh sách bài học bên trong
            var dsChuong = _context.ChuongHocs
                .Include(c => c.BaiHocs)
                .Where(c => c.KhoaHocId == khoaHocId)
                .OrderBy(c => c.ThuTu)
                .ToList();

            return View(dsChuong);
        }

        // POST: Thêm Chương mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(int khoaHocId, string tenChuong, int thuTu)
        {
            if (string.IsNullOrEmpty(tenChuong))
            {
                TempData["Error"] = "Tên chương không được để trống!";
                return RedirectToAction("Index", new { khoaHocId = khoaHocId });
            }

            var chuong = new ChuongHoc
            {
                TenChuong = tenChuong,
                ThuTu = thuTu,
                KhoaHocId = khoaHocId
            };

            _context.ChuongHocs.Add(chuong);
            _context.SaveChanges();

            TempData["Success"] = "Đã thêm chương mới!";
            return RedirectToAction("Index", new { khoaHocId = khoaHocId });
        }

        // POST: Xóa Chương
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id, int khoaHocId)
        {
            var chuong = _context.ChuongHocs.Include(c => c.BaiHocs).FirstOrDefault(c => c.Id == id);
            if (chuong != null)
            {
                // Nếu chương có bài học, không cho xóa (để bảo vệ dữ liệu)
                if (chuong.BaiHocs != null && chuong.BaiHocs.Any())
                {
                    TempData["Error"] = "Không thể xóa chương này vì đang có bài học bên trong!";
                }
                else
                {
                    _context.ChuongHocs.Remove(chuong);
                    _context.SaveChanges();
                    TempData["Success"] = "Đã xóa chương!";
                }
            }
            return RedirectToAction("Index", new { khoaHocId = khoaHocId });
        }
    }
}