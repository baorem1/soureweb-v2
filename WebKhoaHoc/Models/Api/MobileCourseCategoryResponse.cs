namespace WebKhoaHoc.Models.Api;

/// <summary>Danh mục hiển thị trong bộ lọc khóa học mobile.</summary>
/// <param name="Id">Mã danh mục.</param>
/// <param name="Name">Tên danh mục.</param>
/// <param name="CourseCount">Số khóa học đang mở trong danh mục.</param>
public sealed record MobileCourseCategoryResponse(
    int Id,
    string Name,
    int CourseCount);
