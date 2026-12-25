using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Services;

public sealed class ThongBaoService
{
    private readonly AppDbContext _context;

    public ThongBaoService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<int> BroadcastToAllUsersAsync(
        string title,
        string content,
        IReadOnlyCollection<ThongBaoTepDinhKem> attachments,
        CancellationToken cancellationToken = default)
    {
        var userIds = await _context.Users
            .AsNoTracking()
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);
        if (userIds.Count == 0)
            return 0;

        var eventKey = $"admin-broadcast:{Guid.NewGuid():N}";
        var now = DateTime.Now;
        var notifications = userIds.Select(userId => new ThongBao
        {
            UserId = userId,
            Loai = LoaiThongBao.ThongBaoAdmin,
            TieuDe = title,
            NoiDung = content,
            DuongDan = "/ThongBao",
            MaSuKien = eventKey,
            NgayTao = now,
            TepDinhKems = attachments.Select(attachment => new ThongBaoTepDinhKem
            {
                TenGoc = attachment.TenGoc,
                TenLuu = attachment.TenLuu,
                ContentType = attachment.ContentType,
                KichThuoc = attachment.KichThuoc
            }).ToList()
        }).ToList();

        _context.ThongBaos.AddRange(notifications);
        await _context.SaveChangesAsync(cancellationToken);
        return userIds.Count;
    }

    public async Task<bool> AddIfMissingAsync(
        string userId,
        LoaiThongBao loai,
        string tieuDe,
        string noiDung,
        string duongDan,
        string maSuKien,
        int? doiTuongId = null,
        CancellationToken cancellationToken = default)
    {
        var exists = await _context.ThongBaos.AnyAsync(notification =>
            notification.UserId == userId &&
            notification.MaSuKien == maSuKien,
            cancellationToken);
        if (exists)
            return false;

        _context.ThongBaos.Add(new ThongBao
        {
            UserId = userId,
            Loai = loai,
            TieuDe = tieuDe,
            NoiDung = noiDung,
            DuongDan = duongDan,
            MaSuKien = maSuKien,
            DoiTuongId = doiTuongId,
            NgayTao = DateTime.Now
        });
        return true;
    }

    public async Task NotifyCoursePublishedAsync(
        KhoaHoc course,
        CancellationToken cancellationToken = default)
    {
        var eventKey = $"course-published:{course.Id}";
        var existingUserIds = await _context.ThongBaos
            .AsNoTracking()
            .Where(notification => notification.MaSuKien == eventKey)
            .Select(notification => notification.UserId)
            .ToListAsync(cancellationToken);
        var existing = existingUserIds.ToHashSet(StringComparer.Ordinal);
        var users = await _context.Users
            .AsNoTracking()
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);
        var now = DateTime.Now;

        _context.ThongBaos.AddRange(users
            .Where(userId => !existing.Contains(userId))
            .Select(userId => new ThongBao
            {
                UserId = userId,
                Loai = LoaiThongBao.KhoaHocMoi,
                TieuDe = "Khóa học mới",
                NoiDung = $"Khóa học \"{course.TenKhoaHoc}\" hiện đã mở đăng ký.",
                DuongDan = $"/KhoaHoc/ChiTiet/{course.Id}",
                MaSuKien = eventKey,
                DoiTuongId = course.Id,
                NgayTao = now
            }));

        await _context.SaveChangesAsync(cancellationToken);
    }

    public Task<int> DeleteCoursePublishedNotificationsAsync(
        int courseId,
        CancellationToken cancellationToken = default)
    {
        var eventKey = $"course-published:{courseId}";
        return _context.ThongBaos
            .Where(notification => notification.MaSuKien == eventKey)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task CreateStudyRemindersAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var enrollments = await _context.DangKyKhoaHocs
            .AsNoTracking()
            .Where(enrollment => enrollment.UserId == userId)
            .Select(enrollment => new
            {
                enrollment.Id,
                enrollment.KhoaHocId,
                enrollment.LastActivityAt,
                CourseName = enrollment.KhoaHoc.TenKhoaHoc,
                LessonCount = _context.BaiHocs.Count(lesson =>
                    lesson.ChuongHoc.KhoaHocId == enrollment.KhoaHocId)
            })
            .ToListAsync(cancellationToken);

        if (enrollments.Count == 0)
            return;

        var courseIds = enrollments.Select(enrollment => enrollment.KhoaHocId).ToArray();
        var completedByCourse = await _context.TienDoHocs
            .AsNoTracking()
            .Where(progress =>
                progress.UserId == userId &&
                progress.DaHoanThanh &&
                courseIds.Contains(progress.BaiHoc.ChuongHoc.KhoaHocId))
            .GroupBy(progress => progress.BaiHoc.ChuongHoc.KhoaHocId)
            .Select(group => new
            {
                CourseId = group.Key,
                CompletedCount = group.Select(progress => progress.BaiHocId).Distinct().Count()
            })
            .ToDictionaryAsync(item => item.CourseId, item => item.CompletedCount, cancellationToken);

        var cutoff = DateTime.Now.AddDays(-3);
        var changed = false;
        foreach (var enrollment in enrollments)
        {
            var completedCount = completedByCourse.GetValueOrDefault(enrollment.KhoaHocId);
            if (enrollment.LessonCount == 0 ||
                completedCount >= enrollment.LessonCount ||
                enrollment.LastActivityAt > cutoff)
            {
                continue;
            }

            var eventKey = $"study-reminder:{enrollment.Id}:{enrollment.LastActivityAt.Ticks}";
            changed |= await AddIfMissingAsync(
                userId,
                LoaiThongBao.NhacHocTap,
                "Đã đến lúc học tiếp",
                $"Bạn đã tạm ngưng khóa học \"{enrollment.CourseName}\" vài ngày. Tiếp tục từ bài học gần nhất nhé.",
                $"/HocTap/Index/{enrollment.KhoaHocId}",
                eventKey,
                enrollment.KhoaHocId,
                cancellationToken);
        }

        if (changed)
            await _context.SaveChangesAsync(cancellationToken);
    }
}
