using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Controllers
{
    public class DanhMucController : Controller
    {
        private readonly AppDbContext _context;

        public DanhMucController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /DanhMuc/ChiTiet/5
        public IActionResult ChiTiet(int id, string sortOrder, decimal? minPrice, decimal? maxPrice)
        {
            // Lấy thông tin danh mục hiện tại
            var danhMuc = _context.DanhMucs.FirstOrDefault(d => d.Id == id);
            if (danhMuc == null) return NotFound();

            // Lấy tất cả danh mục để làm bộ lọc bên trái
            ViewBag.DanhMucs = _context.DanhMucs.Where(d => d.HienThi == true).ToList();
            ViewBag.CurrentDanhMucId = id;
            ViewBag.CurrentSort = sortOrder;

            // Truy vấn khóa học thuộc danh mục này
            var query = _context.KhoaHocs
                .Include(k => k.GiangVien)
                .Include(k => k.DanhGias)
                .Where(k => k.TrangThai == true && k.DanhMucId == id);

            // Xử lý Bộ lọc giá (nếu có)
            if (minPrice.HasValue)
            {
                query = query.Where(k => (k.GiaKhuyenMai.HasValue ? k.GiaKhuyenMai : k.GiaGoc) >= minPrice.Value);
            }
            if (maxPrice.HasValue)
            {
                query = query.Where(k => (k.GiaKhuyenMai.HasValue ? k.GiaKhuyenMai : k.GiaGoc) <= maxPrice.Value);
            }

            // Xử lý Sắp xếp
            switch (sortOrder)
            {
                case "rating":
                    // Sắp xếp theo điểm đánh giá trung bình giảm dần
                    query = query.OrderByDescending(k => k.DanhGias.Any() ? k.DanhGias.Average(d => d.SoSao) : 0);
                    break;
                case "newest":
                    query = query.OrderByDescending(k => k.NgayTao);
                    break;
                default: // "popular"
                    // Sắp xếp theo ID giảm dần (mới nhất lên đầu)
                    query = query.OrderByDescending(k => k.Id);
                    break;
            }

            var khoaHocs = query.ToList();

            ViewBag.TenDanhMuc = danhMuc.TenDanhMuc;
            ViewBag.SoLuongKhoaHoc = khoaHocs.Count;

            return View(khoaHocs);
        }
    }
}