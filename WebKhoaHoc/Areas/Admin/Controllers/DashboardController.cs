using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Areas.Admin.Models;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using System.Globalization;
using System.Net;
using System.Text.Json;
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
        public async Task<IActionResult> AskAgent(
            string question,
            DateTime? startDate,
            DateTime? endDate,
            string? historyJson,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                return BadRequest(new { answer = "Vui lòng nhập câu hỏi." });
            }
            if (question.Length > 500)
            {
                return BadRequest(new { answer = "Câu hỏi không được dài quá 500 ký tự." });
            }
            if (historyJson?.Length > 12000)
            {
                return BadRequest(new { answer = "Lịch sử hội thoại quá dài. Hãy bắt đầu cuộc trò chuyện mới." });
            }

            List<AdminAgentChatMessage> history;
            try
            {
                history = string.IsNullOrWhiteSpace(historyJson)
                    ? new List<AdminAgentChatMessage>()
                    : JsonSerializer.Deserialize<List<AdminAgentChatMessage>>(
                        historyJson,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                        ?? new List<AdminAgentChatMessage>();
            }
            catch (JsonException)
            {
                return BadRequest(new { answer = "Không đọc được lịch sử hội thoại. Hãy bắt đầu cuộc trò chuyện mới." });
            }

            if (history.Count > 8 || history.Any(message => message == null ||
                (message.Role != "user" && message.Role != "model") ||
                string.IsNullOrWhiteSpace(message.Content) ||
                message.Content.Length > (message.Role == "user" ? 500 : 1500)))
            {
                return BadRequest(new { answer = "Lịch sử hội thoại không hợp lệ. Hãy bắt đầu cuộc trò chuyện mới." });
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

            var tongDoanhThu = await _context.DonHangs
                .Where(order => order.TrangThai == TrangThaiDonHang.DaThanhToan)
                .SumAsync(order => (decimal?)order.ThanhTien, cancellationToken) ?? 0;
            var tongDonDaThanhToan = await _context.DonHangs
                .CountAsync(order => order.TrangThai == TrangThaiDonHang.DaThanhToan, cancellationToken);
            var tongLuotDangKy = await _context.DangKyKhoaHocs.CountAsync(cancellationToken);
            var tongKhoaHocHienThi = await _context.KhoaHocs.CountAsync(course => course.TrangThai, cancellationToken);
            var tongChungChi = await _context.ChungChis.CountAsync(cancellationToken);
            var chungChiHieuLuc = await _context.ChungChis.CountAsync(
                certificate => certificate.TrangThai == TrangThaiChungChi.HieuLuc,
                cancellationToken);
            var chungChiThuHoi = await _context.ChungChis.CountAsync(
                certificate => certificate.TrangThai == TrangThaiChungChi.ThuHoi,
                cancellationToken);
            var chungChiTheoKhoaHoc = await _context.ChungChis
                .AsNoTracking()
                .GroupBy(certificate => certificate.TenKhoaHoc)
                .Select(group => new
                {
                    CourseName = group.Key,
                    Total = group.Count(),
                    Active = group.Count(certificate => certificate.TrangThai == TrangThaiChungChi.HieuLuc)
                })
                .OrderByDescending(item => item.Total)
                .ToListAsync(cancellationToken);
            var danhGiaDaDuyet = _context.DanhGias
                .Where(review => review.DaDuyet && review.SoSao >= 1 && review.SoSao <= 5);
            var tongDanhGia = await danhGiaDaDuyet.CountAsync(cancellationToken);
            var diemDanhGiaTrungBinh = tongDanhGia == 0
                ? 0
                : await danhGiaDaDuyet.AverageAsync(review => review.SoSao, cancellationToken);
            var noiDungKhoaHoc = await _context.KhoaHocs
                .AsNoTracking()
                .OrderBy(course => course.TenKhoaHoc)
                .Select(course => new
                {
                    course.TenKhoaHoc,
                    DanhMuc = course.DanhMuc.TenDanhMuc,
                    course.TrangThai,
                    ChuongHocs = course.ChuongHocs
                        .OrderBy(chapter => chapter.ThuTu)
                        .Select(chapter => new
                        {
                            chapter.TenChuong,
                            BaiHocs = chapter.BaiHocs
                                .OrderBy(lesson => lesson.ThuTu)
                                .Select(lesson => lesson.TieuDe)
                                .ToList()
                        })
                        .ToList()
                })
                .ToListAsync(cancellationToken);
            var baoCaoNoiDungKhoaHoc = noiDungKhoaHoc.Select(course =>
                $"{course.TenKhoaHoc} (danh mục {course.DanhMuc}, " +
                $"{(course.TrangThai ? "đang hiển thị" : "đang ẩn")}): " +
                (course.ChuongHocs.Count == 0
                    ? "chưa có chương"
                    : string.Join("; ", course.ChuongHocs.Select(chapter =>
                        $"{chapter.TenChuong}: {(chapter.BaiHocs.Count == 0 ? "chưa có bài học" : string.Join(", ", chapter.BaiHocs))}"))));

            var thangHienTai = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var thangBatDauBaoCao = thangHienTai.AddMonths(-11);
            var thangKetThucBaoCao = thangHienTai.AddMonths(1);
            var doanhThuTheoThang = await _context.DonHangs
                .AsNoTracking()
                .Where(order =>
                    order.TrangThai == TrangThaiDonHang.DaThanhToan &&
                    order.NgayDat >= thangBatDauBaoCao &&
                    order.NgayDat < thangKetThucBaoCao)
                .GroupBy(order => new { order.NgayDat.Year, order.NgayDat.Month })
                .Select(group => new
                {
                    group.Key.Year,
                    group.Key.Month,
                    Revenue = group.Sum(order => order.ThanhTien),
                    Orders = group.Count()
                })
                .ToListAsync(cancellationToken);
            var doanhThuTheoThangLookup = doanhThuTheoThang.ToDictionary(
                item => new DateTime(item.Year, item.Month, 1));
            var baoCaoTheoThang = Enumerable.Range(0, 12)
                .Select(offset =>
                {
                    var month = thangBatDauBaoCao.AddMonths(offset);
                    return doanhThuTheoThangLookup.TryGetValue(month, out var totals)
                        ? $"{month:MM/yyyy}: {totals.Revenue:N0} đ ({totals.Orders} đơn đã thanh toán)"
                        : $"{month:MM/yyyy}: 0 đ (0 đơn đã thanh toán)";
                });
            var topCoursesAllTime = await _context.DangKyKhoaHocs
                .AsNoTracking()
                .GroupBy(enrollment => enrollment.KhoaHoc.TenKhoaHoc)
                .Select(group => new { Name = group.Key, Count = group.Count() })
                .OrderByDescending(item => item.Count)
                .Take(10)
                .ToListAsync(cancellationToken);

            var context =
                $"Phạm vi: Chỉ số liệu tổng hợp, danh mục và nội dung chương/bài học. " +
                $"Không có tên, email hoặc dữ liệu cá nhân học viên.\n" +
                $"Kỳ đang chọn trên Dashboard: {start:dd/MM/yyyy} - {end:dd/MM/yyyy}\n" +
                $"Trong kỳ đã chọn: doanh thu đã thanh toán {doanhThu:N0} đ; {soDonHang} đơn mọi trạng thái; " +
                $"top khóa học theo lượt đăng ký: {string.Join(", ", topCourses.Select(item => $"{item.Name} ({item.Count} lượt)"))}\n" +
                $"Toàn hệ thống: doanh thu đã thanh toán {tongDoanhThu:N0} đ; {tongDonDaThanhToan} đơn đã thanh toán; " +
                $"{tongLuotDangKy} lượt đăng ký khóa học; {soHocVien} tài khoản học viên; " +
                $"{tongKhoaHocHienThi}/{soKhoaHoc} khóa học đang hiển thị; " +
                $"{tongChungChi} chứng nhận đã cấp ({chungChiHieuLuc} còn hiệu lực, {chungChiThuHoi} đã thu hồi); " +
                $"{tongDanhGia} đánh giá đã duyệt, trung bình {diemDanhGiaTrungBinh:N1}/5; " +
                $"{hoiThoaiChoXuLy} hội thoại cần nhân viên xử lý.\n" +
                $"Chứng nhận theo khóa học: " +
                $"{string.Join(", ", chungChiTheoKhoaHoc.Select(item => $"{item.CourseName} ({item.Total} đã cấp, {item.Active} còn hiệu lực)"))}\n" +
                $"Danh mục, chương và bài học các khóa học: " +
                $"{(baoCaoNoiDungKhoaHoc.Any() ? string.Join(" | ", baoCaoNoiDungKhoaHoc) : "chưa có dữ liệu")}\n" +
                $"Doanh thu theo tháng trong 12 tháng gần nhất (đơn đã thanh toán): {string.Join("; ", baoCaoTheoThang)}\n" +
                $"Top khóa học theo lượt đăng ký toàn hệ thống: " +
                $"{string.Join(", ", topCoursesAllTime.Select(item => $"{item.Name} ({item.Count} lượt)"))}";

            try
            {
                var answer = await _adminAgent.AskAsync(
                    question.Trim(),
                    context,
                    history,
                    cancellationToken);
                return Json(new { answer });
            }
            catch (InvalidOperationException exception)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { answer = exception.Message });
            }
            catch (HttpRequestException exception)
            {
                var statusCode = exception.StatusCode == HttpStatusCode.TooManyRequests
                    ? StatusCodes.Status429TooManyRequests
                    : StatusCodes.Status502BadGateway;
                return StatusCode(statusCode, new { answer = exception.Message });
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return StatusCode(
                    StatusCodes.Status504GatewayTimeout,
                    new { answer = "Gemini phản hồi quá lâu. Vui lòng thử lại." });
            }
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