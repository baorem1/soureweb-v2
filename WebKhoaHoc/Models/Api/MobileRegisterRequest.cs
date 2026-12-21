using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models.Api;

/// <summary>Thông tin dùng để tạo tài khoản học viên từ ứng dụng mobile.</summary>
public sealed record MobileRegisterRequest
{
    /// <summary>Họ tên học viên.</summary>
    [Required, StringLength(100)]
    public required string FullName { get; init; }

    /// <summary>Địa chỉ email dùng đăng nhập và khôi phục mật khẩu.</summary>
    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    /// <summary>Số điện thoại liên hệ.</summary>
    [Required, Phone, StringLength(32)]
    public required string PhoneNumber { get; init; }

    /// <summary>Mật khẩu tài khoản, tối thiểu 12 ký tự.</summary>
    [Required, MinLength(12), StringLength(100)]
    public required string Password { get; init; }
}
