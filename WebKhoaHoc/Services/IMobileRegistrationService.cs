using WebKhoaHoc.Models.Api;

namespace WebKhoaHoc.Services;

public interface IMobileRegistrationService
{
    Task<MobileRegistrationResult> RegisterAsync(
        MobileRegisterRequest request,
        CancellationToken cancellationToken);
}

public enum MobileRegistrationStatus
{
    Created,
    EmailAlreadyExists,
    ValidationFailed,
    Failed
}

public sealed record MobileRegistrationResult(
    MobileRegistrationStatus Status,
    IReadOnlyList<string> Errors);
