namespace WebKhoaHoc.Models.Api;

/// <summary>Yêu cầu đổi mật khẩu bằng mật khẩu hiện tại.</summary>
public sealed record ChangeMobilePasswordRequest
{
    public required string CurrentPassword { get; init; }
    public required string NewPassword { get; init; }
    public required string ConfirmPassword { get; init; }
}
