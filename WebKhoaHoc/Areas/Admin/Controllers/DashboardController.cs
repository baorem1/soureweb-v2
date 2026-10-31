using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using System.Globalization;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DashboardController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate)
        {
            // Thiết lập ngày mặc định (7 ngày gần nhất)
            var start = startDate ?? DateTime.Today.AddDays(-7);
            var end = endDate ?? DateTime.Today.AddDays(1); // Để bao trùm hết ngày hôm nay

            ViewBag.StartDate = start.ToString("yyyy-MM-dd");
            ViewBag.EndDate = end.ToString("yyyy-MM-dd");

            // 1. Lọc Doanh Thu theo thời gian
            var doanhThu = await _context.DonHangs
                .Where(d => d.TrangThai == TrangThaiDonHang.DaThanhToan && d.NgayDat >= start && d.NgayDat < end)
                .SumAsync(d => d.ThanhTien);

            var soDonHang = await _context.DonHangs
                .Where(d => d.NgayDat >= start && d.NgayDat < end)
                .CountAsync();

            ViewBag.TongDoanhThu = string.Format(CultureInfo.InvariantCulture, "{0:N0} đ", doanhThu);
            ViewBag.TongDonHang = soDonHang;
            ViewBag.TongHocVien = (await _userManager.GetUsersInRoleAsync("Student")).Count;
            ViewBag.TongKhoaHoc = await _context.KhoaHocs.CountAsync();

            // 2. Thống kê Đánh Giá (Sao)
            var tongDanhGia = await _context.DanhGias.CountAsync();
            var diemTrungBinh = tongDanhGia > 0 ? await _context.DanhGias.AverageAsync(d => d.SoSao) : 0;
            ViewBag.TongDanhGia = tongDanhGia;
            ViewBag.DiemTrungBinh = Math.Round(diemTrungBinh, 1);
            ViewBag.HoiThoaiCanNhanVien = await _context.HoiThoais
                .CountAsync(h => h.TrangThai == TrangThaiHoiThoai.CanNhanVien);
            ViewBag.TongHoiThoai = await _context.HoiThoais.CountAsync();

            // 3. Top 5 Khóa Học Bán Chạy Nhất (Trong khoảng thời gian đã chọn)
            var topKhoaHoc = await _context.DangKyKhoaHocs
                .Include(d => d.KhoaHoc)
                .Where(d => d.NgayDangKy >= start && d.NgayDangKy < end)
                .GroupBy(d => d.KhoaHoc.TenKhoaHoc)
                .Select(g => new { Ten = g.Key, SoLuong = g.Count() })
                .OrderByDescending(x => x.SoLuong)
                .Take(5)
                .ToListAsync();

            ViewBag.TopKhoaHocs = topKhoaHoc;

            // 4. Biểu đồ doanh thu theo ngày (Trong khoảng thời gian đã chọn)
            var labels = new List<string>();
            var dataDoanhThu = new List<decimal>();

            // Nếu khoảng thời gian quá dài (hơn 30 ngày), ta sẽ group theo tuần/tháng để biểu đồ không bị rối.
            // Tạm thời ở đây cứ vẽ theo ngày nếu khoảng cách ngắn.
            int days = (int)(end - start).TotalDays;
            if (days <= 31)
            {
                for (int i = 0; i < days; i++)
                {
                    var date = start.AddDays(i);
                    if (date >= DateTime.Today.AddDays(1)) break; // Không vẽ tương lai

                    labels.Add(date.ToString("dd/MM"));
                    var dtNgay = await _context.DonHangs
                        .Where(d => d.TrangThai == TrangThaiDonHang.DaThanhToan && d.NgayDat.Date == date)
                        .SumAsync(d => d.ThanhTien);
                    dataDoanhThu.Add(dtNgay);
                }
            }

            ViewBag.ChartLabels = System.Text.Json.JsonSerializer.Serialize(labels);
            ViewBag.ChartData = System.Text.Json.JsonSerializer.Serialize(dataDoanhThu);

            // 5. 5 Đơn Hàng Mới Nhất
            ViewBag.DonHangGanDay = await _context.DonHangs
                .Include(d => d.User)
                .OrderByDescending(d => d.NgayDat)
                .Take(5)
                .ToListAsync();

            return View();
        }
    }
}