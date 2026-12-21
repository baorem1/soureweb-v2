using WebKhoaHoc.Models.Api;

namespace WebKhoaHoc.Services;

public interface IMobileGoogleLoginService
{
    Task<MobileGoogleLoginResult> LoginAsync(
        MobileGoogleLoginRequest request,
        CancellationToken cancellationToken);
}

public enum MobileGoogleLoginStatus
{
    Succeeded,
    InvalidGoogleToken,
    NotConfigured,
    Failed
}

public sealed record MobileGoogleLoginResult(
    MobileGoogleLoginStatus Status,
    MobileLoginResponse? Response);
