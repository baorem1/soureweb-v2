using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class HocVienController : Controller
    {
        private readonly AppDbContext _context;

        public HocVienController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Hiển thị danh sách học viên đã mua khóa học
        public IActionResult Index()
        {
            var danhSachDangKy = _context.DangKyKhoaHocs
                .Include(d => d.User)
                .Include(d => d.KhoaHoc)
                .OrderByDescending(d => d.NgayDangKy)
                .ToList();

            return View(danhSachDangKy);
        }

        // 2. Xem tiến độ học của từng học viên
        public IActionResult TienDo(int id) // id là KhoaHocId
        {
            var khoaHoc = _context.KhoaHocs
                .Include(k => k.ChuongHocs)
                    .ThenInclude(c => c.BaiHocs)
                .FirstOrDefault(k => k.Id == id);

            if (khoaHoc == null) return NotFound();

            // Lấy tất cả học viên đã mua khóa này và tiến độ của họ
            var hocViens = _context.DangKyKhoaHocs
                .Include(d => d.User)
                .Where(d => d.KhoaHocId == id)
                .ToList();

            ViewBag.KhoaHoc = khoaHoc;
            ViewBag.HocViens = hocViens;

            return View();
        }
    }
}