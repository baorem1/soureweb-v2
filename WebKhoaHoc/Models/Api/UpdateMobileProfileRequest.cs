namespace WebKhoaHoc.Models.Api;

/// <summary>Thông tin hồ sơ người dùng được cập nhật từ ứng dụng mobile.</summary>
public sealed record UpdateMobileProfileRequest
{
    public required string FullName { get; init; }
    public string? PhoneNumber { get; init; }
    public DateOnly? BirthDate { get; init; }
}
