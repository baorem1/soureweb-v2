using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models.Api;

/// <summary>Google ID token dùng để đăng nhập vào ứng dụng mobile.</summary>
public sealed record MobileGoogleLoginRequest
{
    /// <summary>ID token do Google Sign-In cấp cho ứng dụng.</summary>
    [Required, StringLength(8192)]
    public required string IdToken { get; init; }
}
