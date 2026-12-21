using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models.Api;

/// <summary>Yêu cầu đổi mật khẩu bằng mật khẩu hiện tại.</summary>
public sealed record ChangeMobilePasswordRequest
{
    public required string CurrentPassword { get; init; }

    [Required, MinLength(6)]
    public required string NewPassword { get; init; }

    [Required, MinLength(6)]
    public required string ConfirmPassword { get; init; }
}
