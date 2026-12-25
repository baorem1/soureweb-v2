using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using WebKhoaHoc.Data;
using WebKhoaHoc.Helpers;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.ViewModels;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class HocVienController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public HocVienController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // 1. Hiển thị danh sách học viên đã mua khóa học
        public async Task<IActionResult> Index(string? q, int? khoaHocId)
        {
            var query = _context.DangKyKhoaHocs
                .Include(d => d.User)
                .Include(d => d.KhoaHoc)
                    .ThenInclude(course => course.ChuongHocs)
                        .ThenInclude(chapter => chapter.BaiHocs)
                .AsQueryable();

            if (khoaHocId.HasValue)
                query = query.Where(d => d.KhoaHocId == khoaHocId.Value);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var keyword = q.Trim().ToLower();
                query = query.Where(d =>
                    d.User.HoTen.ToLower().Contains(keyword) ||
                    (d.User.Email != null && d.User.Email.ToLower().Contains(keyword)) ||
                    d.KhoaHoc.TenKhoaHoc.ToLower().Contains(keyword));
            }

            var enrollments = await query
                .AsNoTracking()
                .OrderByDescending(d => d.NgayDangKy)
                .ToListAsync();

            var userIds = enrollments
                .Select(enrollment => enrollment.UserId)
                .Distinct()
                .ToList();
            var completedProgress = await _context.TienDoHocs
                .AsNoTracking()
                .Where(progress => userIds.Contains(progress.UserId) && progress.DaHoanThanh)
                .Select(progress => new
                {
                    progress.UserId,
                    progress.BaiHocId
                })
                .ToListAsync();

            var danhSachHocVien = enrollments
                .GroupBy(enrollment => enrollment.UserId)
                .Select(group =>
                {
                    var user = group.First().User;
                    var courses = group
                        .GroupBy(enrollment => enrollment.KhoaHocId)
                        .Select(courseGroup =>
                        {
                            var enrollment = courseGroup
                                .OrderByDescending(item => item.NgayDangKy)
                                .First();
                            var course = enrollment.KhoaHoc;
                            var lessonIds = course.ChuongHocs
                                .SelectMany(chapter => chapter.BaiHocs)
                                .Select(lesson => lesson.Id)
                                .Distinct()
                                .ToList();
                            var completedCount = completedProgress
                                .Where(progress =>
                                    progress.UserId == group.Key &&
                                    lessonIds.Contains(progress.BaiHocId))
                                .Select(progress => progress.BaiHocId)
                                .Distinct()
                                .Count();
                            var totalCount = lessonIds.Count;
                            return new AdminStudentCourseViewModel
                            {
                                CourseId = course.Id,
                                CourseName = course.TenKhoaHoc,
                                EnrolledAt = enrollment.NgayDangKy,
                                CompletedLessons = completedCount,
                                TotalLessons = totalCount,
                                ProgressPercent = totalCount == 0
                                    ? 0
                                    : completedCount * 100 / totalCount
                            };
                        })
                        .OrderByDescending(course => course.ProgressPercent)
                        .ThenBy(course => course.CourseName)
                        .ToList();
                    var allLessonCount = courses.Sum(course => course.TotalLessons);
                    var allCompletedCount = courses.Sum(course => course.CompletedLessons);
                    var isLocked = user != null &&
                        user.LockoutEnd.HasValue &&
                        user.LockoutEnd.Value > DateTimeOffset.UtcNow;

                    return new AdminStudentListViewModel
                    {
                        UserId = group.Key,
                        StudentName = user?.HoTen ?? "Học viên",
                        Email = user?.Email ?? string.Empty,
                        PhoneNumber = user?.PhoneNumber,
                        AvatarUrl = user?.AnhDaiDien,
                        IsVerified = user?.DaXacThuc == true,
                        IsLocked = isLocked,
                        FirstEnrolledAt = group.Min(item => item.NgayDangKy),
                        LatestEnrolledAt = group.Max(item => item.NgayDangKy),
                        OwnedCourseCount = courses.Count,
                        CompletedCourseCount = courses.Count(course => course.ProgressPercent == 100),
                        CompletedLessonCount = allCompletedCount,
                        TotalLessonCount = allLessonCount,
                        OverallProgressPercent = allLessonCount == 0
                            ? 0
                            : allCompletedCount * 100 / allLessonCount,
                        Courses = courses
                    };
                })
                .OrderByDescending(student => student.LatestEnrolledAt)
                .ToList();

            ViewBag.Search = q;
            ViewBag.KhoaHocId = khoaHocId;
            ViewBag.KhoaHocs = await _context.KhoaHocs
                .AsNoTracking()
                .OrderBy(course => course.TenKhoaHoc)
                .ToListAsync();
            ViewBag.TongHocVien = await _context.DangKyKhoaHocs
                .Select(enrollment => enrollment.UserId)
                .Distinct()
                .CountAsync();
            ViewBag.TongTaiKhoanBiKhoa = await _context.Users
                .CountAsync(user =>
                    user.LockoutEnd.HasValue &&
                    user.LockoutEnd.Value > DateTimeOffset.UtcNow);

            return View(danhSachHocVien);
        }

        [HttpGet]
        public async Task<IActionResult> ChiTiet(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return BadRequest();
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            var ownedCourses = await _context.DangKyKhoaHocs
                .AsNoTracking()
                .Include(item => item.KhoaHoc)
                    .ThenInclude(course => course.ChuongHocs)
                        .ThenInclude(chapter => chapter.BaiHocs)
                .Where(item => item.UserId == userId)
                .OrderByDescending(item => item.NgayDangKy)
                .ToListAsync();

            var completedLessons = await _context.TienDoHocs
                .AsNoTracking()
                .CountAsync(item => item.UserId == userId && item.DaHoanThanh);
            var totalOrders = await _context.DonHangs
                .AsNoTracking()
                .CountAsync(order => order.UserId == userId);
            var paidOrders = await _context.DonHangs
                .AsNoTracking()
                .CountAsync(order =>
                    order.UserId == userId &&
                    order.TrangThai == TrangThaiDonHang.DaThanhToan);
            var totalSpent = await _context.DonHangs
                .AsNoTracking()
                .Where(order =>
                    order.UserId == userId &&
                    order.TrangThai == TrangThaiDonHang.DaThanhToan)
                .SumAsync(order => (decimal?)order.ThanhTien, cancellationToken: default) ?? 0;
            var certificateCount = await _context.ChungChis
                .AsNoTracking()
                .CountAsync(certificate => certificate.UserId == userId);
            var reviewCount = await _context.DanhGias
                .AsNoTracking()
                .CountAsync(review => review.UserId == userId);
            var isLocked = user.LockoutEnd.HasValue &&
                user.LockoutEnd.Value > DateTimeOffset.UtcNow;
            var allCompletedLessonIds = await _context.TienDoHocs
                .AsNoTracking()
                .Where(progress => progress.UserId == userId && progress.DaHoanThanh)
                .Select(progress => progress.BaiHocId)
                .Distinct()
                .ToListAsync();
            var courseDetails = ownedCourses
                .GroupBy(item => item.KhoaHocId)
                .Select(group =>
                {
                    var item = group.OrderByDescending(enrollment => enrollment.NgayDangKy).First();
                    var lessonIds = item.KhoaHoc.ChuongHocs
                        .SelectMany(chapter => chapter.BaiHocs)
                        .Select(lesson => lesson.Id)
                        .Distinct()
                        .ToList();
                    var completedCount = lessonIds.Count(id => allCompletedLessonIds.Contains(id));
                    var totalCount = lessonIds.Count;
                    return new
                    {
                        khoaHocId = item.KhoaHocId,
                        courseName = item.KhoaHoc.TenKhoaHoc,
                        ngayDangKy = item.NgayDangKy.ToString("dd/MM/yyyy HH:mm"),
                        completedLessons = completedCount,
                        totalLessons = totalCount,
                        progressPercent = totalCount == 0 ? 0 : completedCount * 100 / totalCount
                    };
                })
                .OrderByDescending(item => item.progressPercent)
                .ThenBy(item => item.courseName)
                .ToList();

            return Json(new
            {
                userId = user.Id,
                name = user.HoTen,
                email = user.Email,
                phone = user.PhoneNumber,
                avatar = user.AnhDaiDien,
                birthday = user.NgaySinh?.ToString("dd/MM/yyyy"),
                createdAt = user.NgayTao.ToString("dd/MM/yyyy HH:mm"),
                daXacThuc = user.DaXacThuc,
                isLocked,
                completedLessons,
                ownedCourseCount = courseDetails.Count,
                totalOrders,
                paidOrders,
                totalSpent,
                certificateCount,
                reviewCount,
                ownedCourses = courseDetails
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KhoaTaiKhoan(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return this.ErrorOrRedirect(
                    "Không tìm thấy học viên.",
                    nameof(Index),
                    statusCode: StatusCodes.Status404NotFound);
            }

            var lockoutEnabled = await _userManager.SetLockoutEnabledAsync(user, true);
            if (!lockoutEnabled.Succeeded)
                return this.ErrorOrRedirect(FormatIdentityErrors(lockoutEnabled), nameof(Index));

            var lockout = await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
            if (!lockout.Succeeded)
                return this.ErrorOrRedirect(FormatIdentityErrors(lockout), nameof(Index));

            TempData["Success"] = $"Đã khóa tài khoản của {user.HoTen}.";
            return this.RedirectOrJson(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MoKhoaTaiKhoan(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return this.ErrorOrRedirect(
                    "Không tìm thấy học viên.",
                    nameof(Index),
                    statusCode: StatusCodes.Status404NotFound);
            }

            var result = await _userManager.SetLockoutEndDateAsync(user, null);
            if (!result.Succeeded)
                return this.ErrorOrRedirect(FormatIdentityErrors(result), nameof(Index));

            TempData["Success"] = $"Đã mở khóa tài khoản của {user.HoTen}.";
            return this.RedirectOrJson(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapTickXanh(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return this.ErrorOrRedirect(
                    "Không tìm thấy học viên.",
                    nameof(Index),
                    statusCode: StatusCodes.Status404NotFound);
            }

            user.DaXacThuc = !user.DaXacThuc;
            if (user.DaXacThuc)
            {
                user.ThongBaoTickXanhChuaDoc = true;
            }
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
                return this.ErrorOrRedirect(FormatIdentityErrors(result), nameof(Index));

            TempData["Success"] = user.DaXacThuc
                ? $"Đã cấp tick xanh cho {user.HoTen}."
                : $"Đã gỡ tick xanh của {user.HoTen}.";
            return this.RedirectOrJson(nameof(Index));
        }

        private static string FormatIdentityErrors(IdentityResult result) =>
            string.Join("; ", result.Errors.Select(error => error.Description));

        // 2. Xem tiến độ học của từng học viên
        public async Task<IActionResult> TienDo(int id) // id là KhoaHocId
        {
            var khoaHoc = await _context.KhoaHocs
                .Include(k => k.ChuongHocs)
                    .ThenInclude(c => c.BaiHocs)
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.Id == id);

            if (khoaHoc == null) return NotFound();

            // Lấy tất cả học viên đã mua khóa này và tiến độ của họ
            var hocViens = await _context.DangKyKhoaHocs
                .Include(d => d.User)
                .Where(d => d.KhoaHocId == id)
                .AsNoTracking()
                .ToListAsync();

            var baiHocIds = khoaHoc.ChuongHocs.SelectMany(c => c.BaiHocs).Select(b => b.Id).ToList();
            var tienDos = await _context.TienDoHocs
                .Include(t => t.BaiHoc)
                .Where(t => baiHocIds.Contains(t.BaiHocId) && t.DaHoanThanh)
                .AsNoTracking()
                .ToListAsync();
            var tongSoBai = baiHocIds.Count;
            var students = hocViens.Select(hv =>
            {
                var completed = tienDos.Where(t => t.UserId == hv.UserId).OrderByDescending(t => t.NgayHoanThanh).ToList();
                var completedCount = completed.Select(t => t.BaiHocId).Distinct().Count();
                return new AdminStudentProgressViewModel
                {
                    UserId = hv.UserId,
                    StudentName = hv.User?.HoTen ?? "Học viên",
                    Email = hv.User?.Email ?? string.Empty,
                    CompletedLessons = completedCount,
                    TotalLessons = tongSoBai,
                    ProgressPercent = tongSoBai == 0 ? 0 : completedCount * 100 / tongSoBai,
                    LastLessonTitle = completed.FirstOrDefault()?.BaiHoc?.TieuDe,
                    LastCompletedAt = completed.FirstOrDefault()?.NgayHoanThanh
                };
            }).OrderByDescending(x => x.ProgressPercent).ThenBy(x => x.StudentName).ToList();

            var model = new AdminProgressViewModel
            {
                CourseId = khoaHoc.Id,
                CourseName = khoaHoc.TenKhoaHoc,
                TotalLessons = tongSoBai,
                TotalStudents = students.Count,
                CompletedStudents = students.Count(x => x.ProgressPercent == 100),
                AverageProgress = students.Count == 0 ? 0 : Math.Round(students.Average(x => x.ProgressPercent), 1),
                Students = students
            };

            return View(model);
        }
    }
}