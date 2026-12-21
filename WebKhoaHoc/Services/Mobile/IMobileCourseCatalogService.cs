using WebKhoaHoc.Models.Api;

namespace WebKhoaHoc.Services;

public interface IMobileCourseCatalogService
{
    Task<MobileCourseCatalogResponse> GetCatalogAsync(
        string? search,
        int? categoryId,
        int? level,
        string? priceFilter,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<MobileCourseDetailResponse?> GetCourseAsync(
        int id,
        CancellationToken cancellationToken);

    Task<MobileLearningResponse?> GetLearningAsync(
        int id,
        string userId,
        CancellationToken cancellationToken);

    Task<bool> CompleteLessonAsync(
        int courseId,
        int lessonId,
        string userId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<MobileOwnedCourseResponse>> GetOwnedCoursesAsync(
        string userId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<MobileCertificateResponse>> GetCertificatesAsync(
        string userId,
        CancellationToken cancellationToken);

    Task<MobileCertificateResponse?> GetCertificateAsync(
        string userId,
        int courseId,
        CancellationToken cancellationToken);

    Task<MobileLessonVideoResponse?> GetLessonVideoAsync(
        int courseId,
        int lessonId,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken);
}
