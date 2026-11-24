using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Areas.Admin.Models;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using System.Globalization;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IAdminAgentService _adminAgent;

        public DashboardController(AppDbContext context, IAdminAgentService adminAgent)
        {
            _context = context;
            _adminAgent = adminAgent;
        }

        public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate)
        {
            var (start, end, endExclusive) = GetDateRange(startDate, endDate);

            ViewBag.StartDate = start.ToString("yyyy-MM-dd");
            ViewBag.EndDate = end.ToString("yyyy-MM-dd");

            var doanhThu = await GetRevenueAsync(start, endExclusive);
            var periodLength = endExclusive - start;
            var doanhThuTruoc = await GetRevenueAsync(start - periodLength, start);
            ViewBag.DoanhThuTang = doanhThuTruoc == 0
                ? (decimal?)null
                : (doanhThu - doanhThuTruoc) / doanhThuTruoc * 100;

            var soDonHang = await _context.DonHangs
                .Where(d => d.NgayDat >= start && d.NgayDat < endExclusive)
                .CountAsync();

            ViewBag.TongDoanhThu = string.Format(CultureInfo.InvariantCulture, "{0:N0} đ", doanhThu);
            ViewBag.TongDonHang = soDonHang;
            ViewBag.TongHocVien = await GetStudentCountAsync();
            ViewBag.TongKhoaHoc = await _context.KhoaHocs.CountAsync();

            var tongDanhGia = await _context.DanhGias.CountAsync(
                d => d.DaDuyet && d.SoSao >= 1 && d.SoSao <= 5);
            var diemTrungBinh = tongDanhGia > 0
                ? await _context.DanhGias
                    .Where(d => d.DaDuyet && d.SoSao >= 1 && d.SoSao <= 5)
                    .AverageAsync(d => d.SoSao)
                : 0;
            ViewBag.TongDanhGia = tongDanhGia;
            ViewBag.DiemTrungBinh = Math.Round(diemTrungBinh, 1);
            ViewBag.HoiThoaiCanNhanVien = await _context.HoiThoais
                .CountAsync(h => h.TrangThai == TrangThaiHoiThoai.CanNhanVien);
            ViewBag.TongHoiThoai = await _context.HoiThoais.CountAsync();

            // 3. Top 5 Khóa Học Bán Chạy Nhất (Trong khoảng thời gian đã chọn)
            var topKhoaHoc = await _context.DangKyKhoaHocs
                .AsNoTracking()
                .Where(d => d.NgayDangKy >= start && d.NgayDangKy < endExclusive)
                .GroupBy(d => new { d.KhoaHocId, d.KhoaHoc.TenKhoaHoc })
                .Select(g => new DashboardCourseEnrollmentViewModel
                {
                    CourseId = g.Key.KhoaHocId,
                    CourseName = g.Key.TenKhoaHoc,
                    EnrollmentCount = g.Count()
                })
                .OrderByDescending(x => x.EnrollmentCount)
                .Take(5)
                .ToListAsync();

            var topCourseIds = topKhoaHoc.Select(course => course.CourseId).ToArray();
            if (topCourseIds.Length > 0)
            {
                var studentEnrollments = await _context.DangKyKhoaHocs
                    .AsNoTracking()
                    .Where(enrollment =>
                        topCourseIds.Contains(enrollment.KhoaHocId) &&
                        enrollment.NgayDangKy >= start &&
                        enrollment.NgayDangKy < endExclusive)
                    .OrderByDescending(enrollment => enrollment.NgayDangKy)
                    .Select(enrollment => new
                    {
                        enrollment.KhoaHocId,
                        Student = new DashboardEnrolledStudentViewModel
                        {
                            FullName = enrollment.User.HoTen,
                            Email = enrollment.User.Email,
                            EnrolledAt = enrollment.NgayDangKy
                        }
                    })
                    .ToListAsync();

                foreach (var course in topKhoaHoc)
                {
                    course.Students = studentEnrollments
                        .Where(enrollment => enrollment.KhoaHocId == course.CourseId)
                        .Select(enrollment => enrollment.Student)
                        .ToList();
                }
            }

            ViewBag.TopKhoaHocs = topKhoaHoc;

            var labels = new List<string>();
            var dataDoanhThu = new List<decimal>();
            var doanhThuTheoNgay = await _context.DonHangs
                .Where(d =>
                    d.TrangThai == TrangThaiDonHang.DaThanhToan &&
                    d.NgayDat >= start &&
                    d.NgayDat < endExclusive)
                .GroupBy(d => d.NgayDat.Date)
                .Select(group => new { Ngay = group.Key, Tien = group.Sum(d => d.ThanhTien) })
                .ToListAsync();
            var days = (int)(endExclusive - start).TotalDays;

            if (days <= 90)
            {
                var totalsByDay = doanhThuTheoNgay.ToDictionary(item => item.Ngay.Date, item => item.Tien);
                for (var date = start; date < endExclusive; date = date.AddDays(1))
                {
                    labels.Add(date.ToString("dd/MM"));
                    dataDoanhThu.Add(totalsByDay.TryGetValue(date, out var total) ? total : 0);
                }
            }
            else if (days <= 365)
            {
                var totalsByWeek = doanhThuTheoNgay
                    .GroupBy(item => StartOfWeek(item.Ngay))
                    .ToDictionary(group => group.Key, group => group.Sum(item => item.Tien));
                for (var week = StartOfWeek(start); week < endExclusive; week = week.AddDays(7))
                {
                    labels.Add(week.ToString("dd/MM"));
                    dataDoanhThu.Add(totalsByWeek.TryGetValue(week, out var total) ? total : 0);
                }
            }
            else
            {
                var totalsByMonth = doanhThuTheoNgay
                    .GroupBy(item => new DateTime(item.Ngay.Year, item.Ngay.Month, 1))
                    .ToDictionary(group => group.Key, group => group.Sum(item => item.Tien));
                for (var month = new DateTime(start.Year, start.Month, 1);
                     month < endExclusive;
                     month = month.AddMonths(1))
                {
                    labels.Add(month.ToString("MM/yyyy"));
                    dataDoanhThu.Add(totalsByMonth.TryGetValue(month, out var total) ? total : 0);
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AskAgent(string question, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                return BadRequest(new { answer = "Vui lòng nhập câu hỏi." });
            }

            var (start, end, endExclusive) = GetDateRange(startDate, endDate);
            var doanhThu = await GetRevenueAsync(start, endExclusive, cancellationToken);
            var soDonHang = await _context.DonHangs
                .CountAsync(d => d.NgayDat >= start && d.NgayDat < endExclusive, cancellationToken);
            var soHocVien = await GetStudentCountAsync(cancellationToken);
            var soKhoaHoc = await _context.KhoaHocs.CountAsync(cancellationToken);
            var hoiThoaiChoXuLy = await _context.HoiThoais.CountAsync(h => h.TrangThai == TrangThaiHoiThoai.CanNhanVien, cancellationToken);
            var topCourses = await _context.DangKyKhoaHocs
                .Where(d => d.NgayDangKy >= start && d.NgayDangKy < endExclusive)
                .Include(d => d.KhoaHoc)
                .GroupBy(d => d.KhoaHoc.TenKhoaHoc)
                .Select(g => new { Name = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(5)
                .ToListAsync(cancellationToken);

            var context = $"Khoảng thời gian: {start:dd/MM/yyyy} - {end:dd/MM/yyyy}\n" +
                          $"Doanh thu đã thanh toán: {doanhThu:N0} đ\n" +
                          $"Số đơn hàng: {soDonHang}\n" +
                          $"Số học viên: {soHocVien}\n" +
                          $"Số khóa học: {soKhoaHoc}\n" +
                          $"Hội thoại cần nhân viên: {hoiThoaiChoXuLy}\n" +
                          $"Top khóa học: {string.Join(", ", topCourses.Select(x => $"{x.Name} ({x.Count} lượt)"))}";

            var answer = await _adminAgent.AskAsync(question.Trim(), context, cancellationToken);
            return Json(new { answer });
        }

        private Task<decimal> GetRevenueAsync(
            DateTime start,
            DateTime endExclusive,
            CancellationToken cancellationToken = default)
        {
            return _context.DonHangs
                .Where(d =>
                    d.TrangThai == TrangThaiDonHang.DaThanhToan &&
                    d.NgayDat >= start &&
                    d.NgayDat < endExclusive)
                .SumAsync(d => d.ThanhTien, cancellationToken);
        }

        private async Task<int> GetStudentCountAsync(CancellationToken cancellationToken = default)
        {
            var studentRoleId = await _context.Roles
                .Where(role => role.Name == "Student")
                .Select(role => role.Id)
                .FirstOrDefaultAsync(cancellationToken);

            return studentRoleId == null
                ? 0
                : await _context.UserRoles.CountAsync(
                    userRole => userRole.RoleId == studentRoleId,
                    cancellationToken);
        }

        private static (DateTime Start, DateTime End, DateTime EndExclusive) GetDateRange(
            DateTime? startDate,
            DateTime? endDate)
        {
            var today = DateTime.Today;
            var start = (startDate ?? today.AddDays(-6)).Date;
            var end = (endDate ?? today).Date;

            if (start > end)
            {
                (start, end) = (end, start);
            }

            if (end > today)
            {
                end = today;
            }

            if (start > end)
            {
                start = end;
            }

            return (start, end, end.AddDays(1));
        }

        private static DateTime StartOfWeek(DateTime date)
        {
            var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
            return date.Date.AddDays(-daysSinceMonday);
        }
    }
}