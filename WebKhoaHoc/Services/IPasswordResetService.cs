namespace WebKhoaHoc.Services;

public interface IPasswordResetService
{
    Task<PasswordResetRequestStatus> RequestCodeAsync(
        string email,
        CancellationToken cancellationToken);

    Task<PasswordResetResult> ResetPasswordAsync(
        string email,
        string code,
        string newPassword,
        CancellationToken cancellationToken);
}

public enum PasswordResetRequestStatus
{
    Accepted,
    EmailUnavailable
}

public enum PasswordResetStatus
{
    Succeeded,
    InvalidCode,
    PasswordRejected
}

public sealed record PasswordResetResult(
    PasswordResetStatus Status,
    IReadOnlyList<string> Errors);
