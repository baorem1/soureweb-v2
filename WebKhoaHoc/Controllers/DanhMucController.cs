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
        public IActionResult ChiTiet(int? id, string? sortOrder, decimal? minPrice, decimal? maxPrice, string? searchString, int? capDo, int? rating)
        {
            // Lấy tất cả danh mục để làm bộ lọc bên trái
            ViewBag.DanhMucs = _context.DanhMucs.Where(d => d.HienThi == true).ToList();
            int? currentCategoryId = id.HasValue && id.Value > 0 ? id.Value : null;
            ViewBag.CurrentDanhMucId = currentCategoryId;
            ViewBag.CurrentSort = sortOrder;
            ViewBag.BaseRoute = currentCategoryId == null
                ? "/DanhMuc/ChiTiet"
                : $"/DanhMuc/ChiTiet/{currentCategoryId}";

            // Truy vấn tất cả hoặc theo danh mục
            var query = _context.KhoaHocs
                .Include(k => k.GiangVien)
                .Include(k => k.DanhGias.Where(d => d.DaDuyet && d.SoSao >= 1 && d.SoSao <= 5))
                .Where(k => k.TrangThai == true);
            if (currentCategoryId.HasValue)
            {
                query = query.Where(k => k.DanhMucId == currentCategoryId.Value);
            }

            // 1. Tìm kiếm theo từ khóa (Tên khóa học hoặc Tên giảng viên)
            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(k => k.TenKhoaHoc.Contains(searchString) || k.GiangVien.HoTen.Contains(searchString));
            }

            // 2. Lọc theo cấp độ
            if (capDo.HasValue && capDo.Value >= 0 && capDo.Value <= 2)
            {
                query = query.Where(k => (int)k.CapDo == capDo.Value);
            }

            // 3. Lọc theo đánh giá (Số sao trung bình)
            if (rating.HasValue && rating.Value > 0)
            {
                query = query.Where(k =>
                    k.DanhGias.Any(d => d.DaDuyet && d.SoSao >= 1 && d.SoSao <= 5) &&
                    k.DanhGias.Where(d => d.DaDuyet && d.SoSao >= 1 && d.SoSao <= 5)
                        .Average(d => d.SoSao) >= rating.Value);
            }

            // 4. Xử lý Bộ lọc giá (nếu có)
            if (minPrice.HasValue)
            {
                query = query.Where(k =>
                    (k.GiaKhuyenMai.HasValue && k.GiaKhuyenMai.Value > 0
                        ? k.GiaKhuyenMai.Value
                        : k.GiaGoc) >= minPrice.Value);
            }
            if (maxPrice.HasValue)
            {
                query = query.Where(k =>
                    (k.GiaKhuyenMai.HasValue && k.GiaKhuyenMai.Value > 0
                        ? k.GiaKhuyenMai.Value
                        : k.GiaGoc) <= maxPrice.Value);
            }

            // 5. Xử lý Sắp xếp
            switch (sortOrder)
            {
                case "rating":
                    query = query.OrderByDescending(k =>
                        k.DanhGias.Any(d => d.DaDuyet && d.SoSao >= 1 && d.SoSao <= 5)
                            ? k.DanhGias.Where(d => d.DaDuyet && d.SoSao >= 1 && d.SoSao <= 5)
                                .Average(d => d.SoSao)
                            : 0);
                    break;
                case "newest":
                    query = query.OrderByDescending(k => k.NgayTao);
                    break;
                default:
                    query = query.OrderByDescending(k => k.DangKyKhoaHocs.Count);
                    break;
            }

            var khoaHocs = query.ToList();

            ViewBag.TenDanhMuc = !currentCategoryId.HasValue
                ? "Tất cả khóa học"
                : _context.DanhMucs
                    .Where(d => d.Id == currentCategoryId.Value)
                    .Select(d => d.TenDanhMuc)
                    .FirstOrDefault() ?? "Danh mục khóa học";
            ViewBag.SoLuongKhoaHoc = khoaHocs.Count;

            // Truyền lại các tham số lọc ra View để giữ trạng thái
            ViewBag.SearchString = searchString;
            ViewBag.CapDo = capDo;
            ViewBag.Rating = rating;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;

            return View(khoaHocs);
        }
    }
}