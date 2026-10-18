using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class HoaDonController : Controller
    {
        private readonly AppDbContext _context;

        public HoaDonController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Hiển thị danh sách hóa đơn
        public IActionResult Index()
        {
            var donHangs = _context.DonHangs
                .Include(d => d.User)
                .Include(d => d.ChiTiets)
                    .ThenInclude(ct => ct.KhoaHoc)
                .OrderByDescending(d => d.NgayDat)
                .ToList();

            return View(donHangs);
        }

        // 2. Xem chi tiết hóa đơn
        public IActionResult ChiTiet(int id)
        {
            var donHang = _context.DonHangs
                .Include(d => d.User)
                .Include(d => d.MaGiamGia)
                .Include(d => d.ChiTiets)
                    .ThenInclude(ct => ct.KhoaHoc)
                .FirstOrDefault(d => d.Id == id);

            if (donHang == null) return NotFound();

            return View(donHang);
        }
    }
}