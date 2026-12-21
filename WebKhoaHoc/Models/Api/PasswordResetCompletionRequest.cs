using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models.Api;

/// <summary>Thông tin xác minh mã OTP và đặt mật khẩu mới.</summary>
public sealed record PasswordResetCompletionRequest
{
    /// <summary>Email đã nhận mã khôi phục.</summary>
    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    /// <summary>Mã OTP gồm sáu chữ số.</summary>
    [Required, RegularExpression(@"^\d{6}$")]
    public required string Code { get; init; }

    /// <summary>Mật khẩu mới của tài khoản.</summary>
    [Required, MinLength(12), StringLength(100)]
    public required string NewPassword { get; init; }
}
