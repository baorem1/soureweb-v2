namespace WebKhoaHoc.Models.Api;

/// <summary>Kết quả danh sách khóa học và bộ lọc cho ứng dụng mobile.</summary>
/// <param name="Courses">Các khóa học trong trang hiện tại.</param>
/// <param name="Categories">Danh mục có khóa học đang mở.</param>
/// <param name="Page">Số trang hiện tại, bắt đầu từ 1.</param>
/// <param name="PageSize">Số khóa học tối đa mỗi trang.</param>
/// <param name="TotalCount">Tổng khóa học thỏa bộ lọc.</param>
public sealed record MobileCourseCatalogResponse(
    IReadOnlyList<MobileCourseResponse> Courses,
    IReadOnlyList<MobileCourseCategoryResponse> Categories,
    int Page,
    int PageSize,
    int TotalCount);
