using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models.Api;

/// <summary>Yêu cầu gửi mã OTP khôi phục mật khẩu đến email.</summary>
public sealed record PasswordResetCodeRequest
{
    /// <summary>Email của tài khoản cần khôi phục mật khẩu.</summary>
    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }
}
