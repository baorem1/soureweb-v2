using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models.Api;

/// <summary>Thông tin đăng nhập của học viên trên ứng dụng mobile.</summary>
public sealed record MobileLoginRequest
{
    /// <summary>Email của tài khoản.</summary>
    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    /// <summary>Mật khẩu tài khoản.</summary>
    [Required, StringLength(100)]
    public required string Password { get; init; }
}
