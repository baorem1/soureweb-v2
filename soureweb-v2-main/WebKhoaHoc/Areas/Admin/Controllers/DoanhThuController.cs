using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using System.Globalization;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DoanhThuController : Controller
    {
        private readonly AppDbContext _context;

        public DoanhThuController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate)
        {
            // 1. Thiết lập thời gian mặc định (Tháng hiện tại)
            var start = startDate ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var end = endDate ?? DateTime.Today.AddDays(1);

            ViewBag.StartDate = start.ToString("yyyy-MM-dd");
            ViewBag.EndDate = end.ToString("yyyy-MM-dd");

            // 2. Lấy danh sách đơn hàng đã thanh toán trong khoảng thời gian
            var query = _context.DonHangs
                .Include(d => d.User)
                .Include(d => d.ChiTiets)
                    .ThenInclude(ct => ct.KhoaHoc)
                        .ThenInclude(k => k.DanhMuc)
                .Where(d => d.TrangThai == TrangThaiDonHang.DaThanhToan && d.NgayDat >= start && d.NgayDat < end);

            var donHangs = await query.OrderByDescending(d => d.NgayDat).ToListAsync();

            // 3. Tính toán các chỉ số tổng quan
            decimal tongDoanhThu = donHangs.Sum(d => d.ThanhTien);
            int tongDonHang = donHangs.Count;
            decimal doanhThuTrungBinh = tongDonHang > 0 ? tongDoanhThu / tongDonHang : 0;

            ViewBag.TongDoanhThu = tongDoanhThu;
            ViewBag.TongDonHang = tongDonHang;
            ViewBag.DoanhThuTrungBinh = doanhThuTrungBinh;

            // 4. Thống kê theo Phương thức thanh toán
            var thongKeThanhToan = donHangs
                .GroupBy(d => d.PhuongThucThanhToan ?? "Khác")
                .Select(g => new { PhuongThuc = g.Key, SoLuong = g.Count(), DoanhThu = g.Sum(d => d.ThanhTien) })
                .ToList();
            ViewBag.ThongKeThanhToan = thongKeThanhToan;

            // 5. Thống kê theo Danh mục khóa học
            var thongKeDanhMuc = donHangs
                .SelectMany(d => d.ChiTiets) // Lấy tất cả chi tiết đơn hàng
                .GroupBy(ct => ct.KhoaHoc.DanhMuc.TenDanhMuc)
                .Select(g => new {
                    TenDanhMuc = g.Key,
                    SoLuongBan = g.Count(),
                    DoanhThu = g.Sum(ct => ct.DonGia)
                })
                .OrderByDescending(x => x.DoanhThu)
                .ToList();
            ViewBag.ThongKeDanhMuc = thongKeDanhMuc;

            // 6. Dữ liệu cho Biểu đồ (Doanh thu theo ngày)
            var labels = new List<string>();
            var dataDoanhThu = new List<decimal>();

            int days = (int)(end - start).TotalDays;
            if (days <= 31) // Nếu khoảng thời gian dưới 1 tháng thì vẽ theo ngày
            {
                for (int i = 0; i < days; i++)
                {
                    var date = start.AddDays(i);
                    if (date >= DateTime.Today.AddDays(1)) break;

                    labels.Add(date.ToString("dd/MM"));
                    var dtNgay = donHangs.Where(d => d.NgayDat.Date == date).Sum(d => d.ThanhTien);
                    dataDoanhThu.Add(dtNgay);
                }
            }

            ViewBag.ChartLabels = System.Text.Json.JsonSerializer.Serialize(labels);
            ViewBag.ChartData = System.Text.Json.JsonSerializer.Serialize(dataDoanhThu);

            // 7. Danh sách đơn hàng chi tiết
            return View(donHangs);
        }
    }
}