namespace WebKhoaHoc.Models.Api;

/// <summary>Thông tin hồ sơ và thành tích học tập của tài khoản mobile hiện tại.</summary>
/// <param name="FullName">Họ tên hiển thị.</param>
/// <param name="Email">Địa chỉ email đăng nhập.</param>
/// <param name="PhoneNumber">Số điện thoại đã đăng ký.</param>
/// <param name="AvatarUrl">Đường dẫn ảnh đại diện, nếu có.</param>
/// <param name="BirthDate">Ngày sinh, nếu đã cập nhật.</param>
/// <param name="RoleName">Tên vai trò tài khoản.</param>
/// <param name="CompletedLessons">Số bài học đã hoàn thành.</param>
/// <param name="OwnedCourses">Số khóa học đã đăng ký.</param>
/// <param name="Level">Cấp độ hiện tại.</param>
/// <param name="LevelName">Tên cấp độ.</param>
/// <param name="LevelProgress">Phần trăm tiến độ đến cấp tiếp theo.</param>
public sealed record MobileProfileResponse(
    string FullName,
    string Email,
    string? PhoneNumber,
    string? AvatarUrl,
    DateOnly? BirthDate,
    string RoleName,
    int CompletedLessons,
    int OwnedCourses,
    int Level,
    string LevelName,
    int LevelProgress);
