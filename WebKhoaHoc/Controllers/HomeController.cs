using Microsoft.AspNetCore.Mvc;
using WebKhoaHoc.Data;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Models.ViewModels;
using WebKhoaHoc.Models;
using System.Linq;

namespace WebKhoaHoc.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        // Trang chủ (Cập nhật thêm searchString, capDo, rating)
        public IActionResult Index(int? categoryId, string? searchString, int? capDo, int? rating)
        {
            // 1. Lấy danh mục đang hiển thị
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

            // 2. Lấy khóa học (có lọc)
            var query = _context.KhoaHocs
                .Include(k => k.DanhMuc)
                .Include(k => k.GiangVien)
                .Include(k => k.DanhGias.Where(d => d.SoSao >= 1 && d.SoSao <= 5))
                .Where(k => k.TrangThai == true);

            // Lọc theo danh mục
            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(k => k.DanhMucId == categoryId.Value);
            }

            // Lọc theo từ khóa (Tên khóa học hoặc Tên giảng viên)
            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(k => k.TenKhoaHoc.Contains(searchString) || k.GiangVien.HoTen.Contains(searchString));
            }

            // Lọc theo cấp độ
            if (capDo.HasValue && capDo.Value >= 0 && capDo.Value <= 2)
            {
                query = query.Where(k => (int)k.CapDo == capDo.Value);
            }

            // Lọc theo đánh giá (Số sao trung bình)
            if (rating.HasValue && rating.Value > 0)
            {
                query = query.Where(k =>
                    k.DanhGias.Any(d => d.SoSao >= 1 && d.SoSao <= 5) &&
                    k.DanhGias.Where(d => d.SoSao >= 1 && d.SoSao <= 5)
                        .Average(d => d.SoSao) >= rating.Value);
            }

            var khoaHocs = query.OrderByDescending(k => k.Id).ToList();

            // 3. Top 4 Khóa học bán chạy (nhiều đăng ký)
            var topKhoaHocs = _context.KhoaHocs
                .Include(k => k.GiangVien)
                .Where(k => k.TrangThai == true)
                .OrderByDescending(k => k.DangKyKhoaHocs.Count)
                .Take(4)
                .ToList();

            // 4. Top 4 Khóa học mới xuất bản
            var newKhoaHocs = _context.KhoaHocs
                .Include(k => k.DanhMuc)
                .Include(k => k.GiangVien)
                .Include(k => k.DanhGias.Where(d => d.SoSao >= 1 && d.SoSao <= 5))
                .Where(k => k.TrangThai == true)
                .OrderByDescending(k => k.NgayTao)
                .Take(4)
                .ToList();

            // 5. Gom dữ liệu vào ViewModel
            var viewModel = new HomeViewModel
            {
                DanhMucs = danhMucs,
                KhoaHocs = khoaHocs,
                TopKhoaHocs = topKhoaHocs,
                NewKhoaHocs = newKhoaHocs
            };

            // Truyền lại các tham số lọc ra View để giữ trạng thái
            ViewBag.SearchString = searchString;
            ViewBag.CapDo = capDo;
            ViewBag.Rating = rating;
            ViewBag.CategoryId = categoryId;

            return View(viewModel);
        }

        // API trả về JSON cho AJAX (Cập nhật để nhận thêm tham số lọc)
        [HttpGet]
        public IActionResult GetCoursesByCategory(int categoryId, string? searchString, int? capDo, int? rating)
        {
            var query = _context.KhoaHocs
                .Include(k => k.GiangVien)
                .Include(k => k.DanhGias.Where(d => d.SoSao >= 1 && d.SoSao <= 5))
                .Where(k => k.TrangThai == true);

            if (categoryId > 0)
            {
                query = query.Where(k => k.DanhMucId == categoryId);
            }

            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(k => k.TenKhoaHoc.Contains(searchString) || k.GiangVien.HoTen.Contains(searchString));
            }

            if (capDo.HasValue && capDo.Value >= 0 && capDo.Value <= 2)
            {
                query = query.Where(k => (int)k.CapDo == capDo.Value);
            }

            if (rating.HasValue && rating.Value > 0)
            {
                query = query.Where(k =>
                    k.DanhGias.Any(d => d.SoSao >= 1 && d.SoSao <= 5) &&
                    k.DanhGias.Where(d => d.SoSao >= 1 && d.SoSao <= 5)
                        .Average(d => d.SoSao) >= rating.Value);
            }

            var khoaHocs = query.OrderByDescending(k => k.Id).ToList();

            // Chuyển dữ liệu sang dạng JSON
            var result = khoaHocs.Select(k => new
            {
                Id = k.Id,
                TenKhoaHoc = k.TenKhoaHoc,
                AnhBia = string.IsNullOrEmpty(k.AnhBia) ? "/images/course-placeholder.svg" : k.AnhBia,
                TenGiangVien = k.GiangVien?.HoTen ?? "Đang cập nhật",
                GiaGoc = k.GiaGoc,
                GiaKhuyenMai = k.GiaKhuyenMai,
                SoSao = k.DanhGias.Any(d => d.SoSao >= 1 && d.SoSao <= 5)
                    ? Math.Round(k.DanhGias
                        .Where(d => d.SoSao >= 1 && d.SoSao <= 5)
                        .Average(d => d.SoSao), 1)
                    : 0,
                TongDanhGia = k.DanhGias.Count(d => d.SoSao >= 1 && d.SoSao <= 5)
            });

            return Json(result);
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }
    }
}