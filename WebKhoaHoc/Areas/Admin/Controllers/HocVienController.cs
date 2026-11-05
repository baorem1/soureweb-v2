using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.ViewModels;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class HocVienController : Controller
    {
        private readonly AppDbContext _context;

        public HocVienController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Hiển thị danh sách học viên đã mua khóa học
        public IActionResult Index()
        {
            var danhSachDangKy = _context.DangKyKhoaHocs
                .Include(d => d.User)
                .Include(d => d.KhoaHoc)
                .OrderByDescending(d => d.NgayDangKy)
                .ToList();

            return View(danhSachDangKy);
        }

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