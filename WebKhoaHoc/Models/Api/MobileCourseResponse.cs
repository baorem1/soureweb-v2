namespace WebKhoaHoc.Models.Api;

/// <summary>Thông tin khóa học hiển thị trong danh sách khám phá.</summary>
/// <param name="Id">Mã khóa học.</param>
/// <param name="Title">Tên khóa học.</param>
/// <param name="ShortDescription">Mô tả ngắn.</param>
/// <param name="CoverImage">Đường dẫn ảnh bìa.</param>
/// <param name="CategoryName">Tên danh mục.</param>
/// <param name="InstructorName">Tên giảng viên.</param>
/// <param name="Price">Giá bán hiện tại.</param>
/// <param name="OriginalPrice">Giá gốc.</param>
/// <param name="IsFree">Cho biết khóa học miễn phí.</param>
/// <param name="Level">Cấp độ khóa học: 0 cơ bản, 1 trung cấp, 2 nâng cao.</param>
/// <param name="DurationMinutes">Thời lượng khóa học, tính bằng phút.</param>
/// <param name="Rating">Điểm đánh giá trung bình.</param>
/// <param name="ReviewCount">Số đánh giá đã duyệt.</param>
/// <param name="IsFeatured">Cho biết khóa học được đánh dấu nổi bật.</param>
public sealed record MobileCourseResponse(
    int Id,
    string Title,
    string ShortDescription,
    string? CoverImage,
    string CategoryName,
    string InstructorName,
    decimal Price,
    decimal OriginalPrice,
    bool IsFree,
    int Level,
    int DurationMinutes,
    double Rating,
    int ReviewCount,
    bool IsFeatured);
