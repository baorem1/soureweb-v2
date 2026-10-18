using Microsoft.AspNetCore.Mvc;
using WebKhoaHoc.Data;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Models.ViewModels;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            // 1. Lấy danh mục đang hiển thị, kèm theo đếm số khóa học
            var danhMucs = _context.DanhMucs
                .Where(d => d.HienThi == true)
                .Select(d => new DanhMuc
                {
                    Id = d.Id,
                    TenDanhMuc = d.TenDanhMuc,
                    MoTa = d.MoTa,
                    HienThi = d.HienThi,
                    KhoaHocs = d.KhoaHocs.Where(k => k.TrangThai == true).ToList()
                })
                .ToList();

            // 2. Lấy 8 khóa học mới nhất đang hiển thị, kèm theo đánh giá
            var khoaHocs = _context.KhoaHocs
                .Include(k => k.DanhMuc)
                .Include(k => k.GiangVien)
                .Include(k => k.DanhGias) // QUAN TRỌNG: Include để lấy điểm đánh giá
                .Where(k => k.TrangThai == true)
                .OrderByDescending(k => k.Id)
                .Take(8)
                .ToList();

            // 3. Gom dữ liệu vào ViewModel
            var viewModel = new HomeViewModel
            {
                DanhMucs = danhMucs,
                KhoaHocs = khoaHocs
            };

            return View(viewModel);
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}