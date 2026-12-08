using WebKhoaHoc.Models.Api;

namespace WebKhoaHoc.Services;

public interface IMobileLoginService
{
    Task<MobileLoginResult> LoginAsync(
        MobileLoginRequest request,
        CancellationToken cancellationToken);
}

public enum MobileLoginStatus
{
    Succeeded,
    InvalidCredentials,
    LockedOut,
    TokenNotConfigured
}

public sealed record MobileLoginResult(
    MobileLoginStatus Status,
    MobileLoginResponse? Response);
