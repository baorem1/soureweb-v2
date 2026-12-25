using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.Api;

namespace WebKhoaHoc.Services;

public sealed class MobileCourseCatalogService : IMobileCourseCatalogService
{
    private readonly AppDbContext _dbContext;
    private readonly IWebHostEnvironment _hostEnvironment;
    private readonly IChungChiService _chungChiService;

    public MobileCourseCatalogService(
        AppDbContext dbContext,
        IWebHostEnvironment hostEnvironment,
        IChungChiService chungChiService)
    {
        _dbContext = dbContext;
        _hostEnvironment = hostEnvironment;
        _chungChiService = chungChiService;
    }

    public async Task<MobileCourseCatalogResponse> GetCatalogAsync(
        string? search,
        int? categoryId,
        int? level,
        string? priceFilter,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var categories = await _dbContext.DanhMucs
            .AsNoTracking()
            .Where(category =>
                category.HienThi &&
                category.KhoaHocs.Any(course => course.TrangThai))
            .OrderBy(category => category.TenDanhMuc)
            .Select(category => new MobileCourseCategoryResponse(
                category.Id,
                category.TenDanhMuc,
                category.KhoaHocs.Count(course => course.TrangThai)))
            .ToListAsync(cancellationToken);

        var query = _dbContext.KhoaHocs
            .AsNoTracking()
            .Where(course => course.TrangThai);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim();
            query = query.Where(course =>
                course.TenKhoaHoc.Contains(searchTerm) ||
                course.GiangVien.HoTen.Contains(searchTerm));
        }

        if (categoryId.HasValue)
            query = query.Where(course => course.DanhMucId == categoryId.Value);

        if (level.HasValue)
            query = query.Where(course => (int)course.CapDo == level.Value);

        query = ApplyPriceFilter(query, priceFilter);

        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(course => course.NoiBat)
            .ThenByDescending(course => course.NgayTao)
            .ThenByDescending(course => course.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(course => new
            {
                course.Id,
                course.TenKhoaHoc,
                course.MoTaNgan,
                course.AnhBia,
                CategoryName = course.DanhMuc.TenDanhMuc,
                InstructorName = course.GiangVien.HoTen,
                course.GiaGoc,
                course.GiaKhuyenMai,
                course.LaMienPhi,
                Level = (int)course.CapDo,
                course.ThoiLuong,
                course.NoiBat,
                Rating = course.DanhGias
                    .Where(review => review.DaDuyet && review.SoSao >= 1 && review.SoSao <= 5)
                    .Average(review => (double?)review.SoSao) ?? 0,
                ReviewCount = course.DanhGias
                    .Count(review => review.DaDuyet && review.SoSao >= 1 && review.SoSao <= 5)
            })
            .ToListAsync(cancellationToken);

        var courses = rows.Select(row =>
        {
            var price = GetEffectivePrice(row.GiaGoc, row.GiaKhuyenMai);
            return new MobileCourseResponse(
                row.Id,
                row.TenKhoaHoc,
                row.MoTaNgan ?? string.Empty,
                row.AnhBia,
                row.CategoryName,
                row.InstructorName,
                price,
                row.GiaGoc,
                row.LaMienPhi || price == 0,
                row.Level,
                row.ThoiLuong,
                row.Rating,
                row.ReviewCount,
                row.NoiBat);
        }).ToArray();

        return new MobileCourseCatalogResponse(
            courses,
            categories,
            page,
            pageSize,
            totalCount);
    }

    public async Task<MobileCourseDetailResponse?> GetCourseAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var course = await _dbContext.KhoaHocs
            .AsNoTracking()
            .Where(item => item.Id == id && item.TrangThai)
            .Include(item => item.DanhMuc)
            .Include(item => item.GiangVien)
            .Include(item => item.DanhGias)
            .Include(item => item.ChuongHocs)
                .ThenInclude(chapter => chapter.BaiHocs)
            .FirstOrDefaultAsync(cancellationToken);

        if (course == null)
            return null;

        var approvedReviews = course.DanhGias
            .Where(review => review.DaDuyet && review.SoSao >= 1 && review.SoSao <= 5)
            .ToArray();
        var price = GetEffectivePrice(course.GiaGoc, course.GiaKhuyenMai);
        var courseResponse = new MobileCourseResponse(
            course.Id,
            course.TenKhoaHoc,
            course.MoTaNgan ?? string.Empty,
            course.AnhBia,
            course.DanhMuc?.TenDanhMuc ?? string.Empty,
            course.GiangVien?.HoTen ?? string.Empty,
            price,
            course.GiaGoc,
            course.LaMienPhi || price == 0,
            (int)course.CapDo,
            course.ThoiLuong,
            approvedReviews.Length == 0 ? 0 : approvedReviews.Average(review => review.SoSao),
            approvedReviews.Length,
            course.NoiBat);
        var chapters = course.ChuongHocs
            .OrderBy(chapter => chapter.ThuTu)
            .Select(chapter => new MobileCourseChapterResponse(
                chapter.TenChuong,
                chapter.BaiHocs
                    .OrderBy(lesson => lesson.ThuTu)
                    .Select(lesson => lesson.TieuDe)
                    .ToArray()))
            .ToArray();
        var firstLesson = course.ChuongHocs
            .OrderBy(chapter => chapter.ThuTu)
            .SelectMany(chapter => chapter.BaiHocs.OrderBy(lesson => lesson.ThuTu))
            .FirstOrDefault();

        return new MobileCourseDetailResponse(
            courseResponse,
            course.MoTaChiTiet ?? string.Empty,
            chapters,
            firstLesson?.HocThu == true ? firstLesson.Id : null);
    }

    public async Task<MobileLearningResponse?> GetLearningAsync(
        int id,
        string userId,
        CancellationToken cancellationToken)
    {
        var course = await _dbContext.KhoaHocs
            .AsNoTracking()
            .Include(item => item.ChuongHocs)
                .ThenInclude(chapter => chapter.BaiHocs)
            .FirstOrDefaultAsync(item => item.Id == id && item.TrangThai, cancellationToken);
        if (course == null)
            return null;

        var owned = await _dbContext.DangKyKhoaHocs
            .AsNoTracking()
            .AnyAsync(
                registration =>
                    registration.KhoaHocId == id &&
                    registration.UserId == userId,
                cancellationToken);

        if (!owned)
        {
            var firstLesson = course.ChuongHocs
                .OrderBy(chapter => chapter.ThuTu)
                .SelectMany(chapter => chapter.BaiHocs
                    .OrderBy(lesson => lesson.ThuTu)
                    .Select(lesson => new { Chapter = chapter, Lesson = lesson }))
                .FirstOrDefault();
            if (firstLesson is null || !firstLesson.Lesson.HocThu)
            {
                return new MobileLearningResponse(
                    course.Id,
                    course.TenKhoaHoc,
                    false,
                    0,
                    0,
                    0,
                    null,
                    Array.Empty<MobileLearningChapterResponse>());
            }

            return new MobileLearningResponse(
                course.Id,
                course.TenKhoaHoc,
                false,
                0,
                1,
                0,
                null,
                [
                    new MobileLearningChapterResponse(
                        firstLesson.Chapter.Id,
                        firstLesson.Chapter.TenChuong,
                        [
                            new MobileLearningLessonResponse(
                                firstLesson.Lesson.Id,
                                firstLesson.Lesson.TieuDe,
                                firstLesson.Lesson.NoiDung,
                                firstLesson.Lesson.VideoUrl,
                                false,
                                false)
                        ])
                ]);
        }

        var allLessons = course.ChuongHocs
            .OrderBy(chapter => chapter.ThuTu)
            .SelectMany(chapter => chapter.BaiHocs
                .OrderBy(lesson => lesson.ThuTu)
                .Select(lesson => new
                {
                    ChapterId = chapter.Id,
                    ChapterTitle = chapter.TenChuong,
                    Lesson = lesson
                }))
            .ToArray();
        var lessonIds = allLessons.Select(item => item.Lesson.Id).ToArray();
        var completedIds = await _dbContext.TienDoHocs
            .AsNoTracking()
            .Where(progress =>
                progress.UserId == userId &&
                progress.DaHoanThanh &&
                lessonIds.Contains(progress.BaiHocId))
            .Select(progress => progress.BaiHocId)
            .ToHashSetAsync(cancellationToken);

        var chapters = course.ChuongHocs
            .OrderBy(chapter => chapter.ThuTu)
            .Select(chapter =>
            {
                var lessons = chapter.BaiHocs
                    .OrderBy(lesson => lesson.ThuTu)
                    .Select(lesson =>
                    {
                        var index = Array.FindIndex(
                            allLessons,
                            item => item.Lesson.Id == lesson.Id);
                        var isCompleted = completedIds.Contains(lesson.Id);
                        var isLocked = !isCompleted &&
                            index > 0 &&
                            !completedIds.Contains(allLessons[index - 1].Lesson.Id);
                        return new MobileLearningLessonResponse(
                            lesson.Id,
                            lesson.TieuDe,
                            lesson.NoiDung,
                            lesson.VideoUrl,
                            isCompleted,
                            isLocked);
                    })
                    .ToArray();
                return new MobileLearningChapterResponse(
                    chapter.Id,
                    chapter.TenChuong,
                    lessons);
            })
            .ToArray();

        var total = allLessons.Length;
        var completed = completedIds.Count;
        var progress = total == 0 ? 0 : completed * 100 / total;
        var lastLessonId = await _dbContext.DangKyKhoaHocs
            .AsNoTracking()
            .Where(registration =>
                registration.KhoaHocId == id &&
                registration.UserId == userId)
            .Select(registration => registration.BaiHocCuoiCungId)
            .FirstOrDefaultAsync(cancellationToken);

        return new MobileLearningResponse(
            course.Id,
            course.TenKhoaHoc,
            true,
            completed,
            total,
            progress,
            lastLessonId,
            chapters);
    }

    public async Task<bool> CompleteLessonAsync(
        int courseId,
        int lessonId,
        string userId,
        CancellationToken cancellationToken)
    {
        var owned = await _dbContext.DangKyKhoaHocs
            .AnyAsync(
                registration =>
                    registration.KhoaHocId == courseId &&
                    registration.UserId == userId,
                cancellationToken);
        if (!owned)
            return false;

        var lesson = await _dbContext.BaiHocs
            .AsNoTracking()
            .Include(item => item.ChuongHoc)
            .FirstOrDefaultAsync(
                item =>
                    item.Id == lessonId &&
                    item.ChuongHoc.KhoaHocId == courseId,
                cancellationToken);
        if (lesson == null)
            return false;

        var allLessons = await _dbContext.BaiHocs
            .AsNoTracking()
            .Where(item => item.ChuongHoc.KhoaHocId == courseId)
            .OrderBy(item => item.ChuongHoc.ThuTu)
            .ThenBy(item => item.ThuTu)
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);
        var lessonIndex = allLessons.IndexOf(lessonId);
        if (lessonIndex > 0)
        {
            var previousId = allLessons[lessonIndex - 1];
            var previousCompleted = await _dbContext.TienDoHocs
                .AnyAsync(
                    progress =>
                        progress.UserId == userId &&
                        progress.BaiHocId == previousId &&
                        progress.DaHoanThanh,
                    cancellationToken);
            if (!previousCompleted)
                return false;
        }

        var progress = await _dbContext.TienDoHocs
            .FirstOrDefaultAsync(
                item =>
                    item.UserId == userId &&
                    item.BaiHocId == lessonId,
                cancellationToken);
        if (progress == null)
        {
            _dbContext.TienDoHocs.Add(new TienDoHoc
            {
                UserId = userId,
                BaiHocId = lessonId,
                DaHoanThanh = true,
                NgayHoanThanh = DateTime.Now
            });
        }
        else
        {
            progress.DaHoanThanh = true;
            progress.NgayHoanThanh = DateTime.Now;
        }

        var registration = await _dbContext.DangKyKhoaHocs
            .FirstAsync(
                item =>
                    item.KhoaHocId == courseId &&
                    item.UserId == userId,
                cancellationToken);
        registration.BaiHocCuoiCungId = lessonId;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var remainingIncomplete = await _dbContext.TienDoHocs
            .AsNoTracking()
            .Where(progress =>
                progress.UserId == userId &&
                progress.DaHoanThanh &&
                allLessons.Contains(progress.BaiHocId))
            .Select(progress => progress.BaiHocId)
            .Distinct()
            .CountAsync(cancellationToken);
        if (remainingIncomplete == allLessons.Count)
        {
            await _chungChiService.CapChungChiAsync(
                userId,
                courseId,
                cancellationToken);
        }
        return true;
    }

    public async Task<IReadOnlyList<MobileOwnedCourseResponse>> GetOwnedCoursesAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var registrations = await _dbContext.DangKyKhoaHocs
            .AsNoTracking()
            .Where(registration => registration.UserId == userId)
            .Include(registration => registration.KhoaHoc)
                .ThenInclude(course => course.ChuongHocs)
                    .ThenInclude(chapter => chapter.BaiHocs)
            .OrderByDescending(registration => registration.NgayDangKy)
            .ToListAsync(cancellationToken);

        var courseIds = registrations
            .Select(registration => registration.KhoaHocId)
            .Distinct()
            .ToArray();
        var completed = await _dbContext.TienDoHocs
            .AsNoTracking()
            .Where(progress =>
                progress.UserId == userId &&
                progress.DaHoanThanh &&
                courseIds.Contains(progress.BaiHoc.ChuongHoc.KhoaHocId))
            .GroupBy(progress => progress.BaiHoc.ChuongHoc.KhoaHocId)
            .Select(group => new
            {
                CourseId = group.Key,
                Count = group.Count()
            })
            .ToDictionaryAsync(
                item => item.CourseId,
                item => item.Count,
                cancellationToken);

        return registrations
            .Where(registration => registration.KhoaHoc != null)
            .Select(registration =>
            {
                var course = registration.KhoaHoc;
                var total = course.ChuongHocs
                    .Sum(chapter => chapter.BaiHocs.Count);
                completed.TryGetValue(course.Id, out var completedCount);
                var progress = total == 0 ? 0 : completedCount * 100 / total;
                return new MobileOwnedCourseResponse(
                    course.Id,
                    course.TenKhoaHoc,
                    course.AnhBia,
                    progress,
                    completedCount,
                    total);
            })
            .ToArray();
    }

    public async Task<IReadOnlyList<MobileCertificateResponse>> GetCertificatesAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var certificates = await _dbContext.ChungChis
            .AsNoTracking()
            .Where(certificate => certificate.UserId == userId)
            .Include(certificate => certificate.KhoaHoc)
            .OrderByDescending(certificate => certificate.NgayCap)
            .ToListAsync(cancellationToken);
        return certificates
            .Select(MapCertificate)
            .ToArray();
    }

    public async Task<MobileCertificateResponse?> GetCertificateAsync(
        string userId,
        int courseId,
        CancellationToken cancellationToken)
    {
        var certificate = await _dbContext.ChungChis
            .AsNoTracking()
            .Include(item => item.KhoaHoc)
            .FirstOrDefaultAsync(
                item =>
                    item.UserId == userId &&
                    item.KhoaHocId == courseId,
                cancellationToken);
        if (certificate == null)
        {
            var created = await _chungChiService.CapChungChiAsync(
                userId,
                courseId,
                cancellationToken);
            certificate = created;
        }
        return certificate == null ? null : MapCertificate(certificate);
    }

    private static MobileCertificateResponse MapCertificate(
        ChungChi certificate)
    {
        var status = certificate.TrangThai switch
        {
            TrangThaiChungChi.ThuHoi => "revoked",
            _ => "valid"
        };
        return new MobileCertificateResponse(
            certificate.Id,
            certificate.KhoaHocId,
            certificate.TenKhoaHoc,
            certificate.TenHocVien,
            certificate.MaChungChi,
            new DateTimeOffset(certificate.NgayHoanThanh),
            new DateTimeOffset(certificate.NgayCap),
            status,
            certificate.LyDoThuHoi);
    }

    public async Task<MobileLessonVideoResponse?> GetLessonVideoAsync(
        int courseId,
        int lessonId,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var lesson = await _dbContext.BaiHocs
            .AsNoTracking()
            .Include(item => item.ChuongHoc)
            .FirstOrDefaultAsync(
                item =>
                    item.Id == lessonId &&
                    item.ChuongHoc.KhoaHocId == courseId,
                cancellationToken);
        if (lesson == null)
            return null;

        var owned = isAdmin || await _dbContext.DangKyKhoaHocs
            .AnyAsync(
                registration =>
                    registration.UserId == userId &&
                    registration.KhoaHocId == courseId,
                cancellationToken);
        var firstLessonId = owned
            ? null
            : await _dbContext.BaiHocs
                .Where(item => item.ChuongHoc.KhoaHocId == courseId)
                .OrderBy(item => item.ChuongHoc.ThuTu)
                .ThenBy(item => item.ThuTu)
                .Select(item => (int?)item.Id)
                .FirstOrDefaultAsync(cancellationToken);
        var canAccess = owned || (lesson.HocThu && firstLessonId == lesson.Id);
        if (!canAccess)
        {
            return new MobileLessonVideoResponse(
                false,
                null,
                null,
                null);
        }

        if (string.IsNullOrWhiteSpace(lesson.VideoUrl))
            return new MobileLessonVideoResponse(true, null, null, null);

        if (lesson.VideoUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            lesson.VideoUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return new MobileLessonVideoResponse(
                true,
                null,
                null,
                lesson.VideoUrl);
        }

        string? filePath = null;
        if (lesson.VideoUrl.StartsWith("/protected-videos/", StringComparison.OrdinalIgnoreCase))
        {
            filePath = Path.Combine(
                _hostEnvironment.ContentRootPath,
                "App_Data",
                "khoahoc",
                "videos",
                Path.GetFileName(lesson.VideoUrl));
        }
        else if (lesson.VideoUrl.StartsWith("/uploads/khoahoc/videos/", StringComparison.OrdinalIgnoreCase))
        {
            filePath = Path.Combine(
                _hostEnvironment.WebRootPath,
                "uploads",
                "khoahoc",
                "videos",
                Path.GetFileName(lesson.VideoUrl));
        }

        if (filePath == null || !File.Exists(filePath))
            return new MobileLessonVideoResponse(true, null, null, null);

        var contentType = Path.GetExtension(filePath).ToLowerInvariant() switch
        {
            ".webm" => "video/webm",
            ".ogv" => "video/ogg",
            _ => "video/mp4"
        };
        return new MobileLessonVideoResponse(
            true,
            filePath,
            contentType,
            null);
    }

    private static IQueryable<KhoaHoc> ApplyPriceFilter(
        IQueryable<KhoaHoc> query,
        string? priceFilter)
    {
        return priceFilter switch
        {
            "free" => query.Where(course =>
                course.LaMienPhi ||
                (course.GiaKhuyenMai.HasValue &&
                    course.GiaKhuyenMai.Value > 0 &&
                    course.GiaKhuyenMai.Value < course.GiaGoc
                    ? course.GiaKhuyenMai.Value
                    : course.GiaGoc) == 0),
            "combo" => query.Where(course =>
                EF.Functions.Like(course.TenKhoaHoc, "%combo%") ||
                EF.Functions.Like(course.MoTaNgan, "%combo%")),
            "99k" => query.Where(course =>
                !course.LaMienPhi &&
                (course.GiaKhuyenMai.HasValue &&
                    course.GiaKhuyenMai.Value > 0 &&
                    course.GiaKhuyenMai.Value < course.GiaGoc
                    ? course.GiaKhuyenMai.Value
                    : course.GiaGoc) > 0 &&
                (course.GiaKhuyenMai.HasValue &&
                    course.GiaKhuyenMai.Value > 0 &&
                    course.GiaKhuyenMai.Value < course.GiaGoc
                    ? course.GiaKhuyenMai.Value
                    : course.GiaGoc) <= 99_000),
            "149k" => query.Where(course =>
                !course.LaMienPhi &&
                (course.GiaKhuyenMai.HasValue &&
                    course.GiaKhuyenMai.Value > 0 &&
                    course.GiaKhuyenMai.Value < course.GiaGoc
                    ? course.GiaKhuyenMai.Value
                    : course.GiaGoc) > 99_000 &&
                (course.GiaKhuyenMai.HasValue &&
                    course.GiaKhuyenMai.Value > 0 &&
                    course.GiaKhuyenMai.Value < course.GiaGoc
                    ? course.GiaKhuyenMai.Value
                    : course.GiaGoc) <= 149_000),
            "199k" => query.Where(course =>
                !course.LaMienPhi &&
                (course.GiaKhuyenMai.HasValue &&
                    course.GiaKhuyenMai.Value > 0 &&
                    course.GiaKhuyenMai.Value < course.GiaGoc
                    ? course.GiaKhuyenMai.Value
                    : course.GiaGoc) > 149_000 &&
                (course.GiaKhuyenMai.HasValue &&
                    course.GiaKhuyenMai.Value > 0 &&
                    course.GiaKhuyenMai.Value < course.GiaGoc
                    ? course.GiaKhuyenMai.Value
                    : course.GiaGoc) <= 199_000),
            "over199k" => query.Where(course =>
                !course.LaMienPhi &&
                (course.GiaKhuyenMai.HasValue &&
                    course.GiaKhuyenMai.Value > 0 &&
                    course.GiaKhuyenMai.Value < course.GiaGoc
                    ? course.GiaKhuyenMai.Value
                    : course.GiaGoc) > 199_000),
            _ => query
        };
    }

    private static decimal GetEffectivePrice(decimal originalPrice, decimal? discountPrice) =>
        discountPrice.HasValue && discountPrice.Value > 0 && discountPrice.Value < originalPrice
            ? discountPrice.Value
            : originalPrice;

}
