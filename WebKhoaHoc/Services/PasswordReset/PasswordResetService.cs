using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Services;

public sealed class PasswordResetService : IPasswordResetService
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan RequestCooldown = TimeSpan.FromMinutes(1);
    private const int MaximumCodeAttempts = 5;

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailService _emailService;
    private readonly IMemoryCache _cache;
    private readonly PasswordResetOtpHasher _otpHasher;
    private readonly ILogger<PasswordResetService> _logger;

    public PasswordResetService(
        UserManager<ApplicationUser> userManager,
        IEmailService emailService,
        IMemoryCache cache,
        PasswordResetOtpHasher otpHasher,
        ILogger<PasswordResetService> logger)
    {
        _userManager = userManager;
        _emailService = emailService;
        _cache = cache;
        _otpHasher = otpHasher;
        _logger = logger;
    }

    public async Task<PasswordResetRequestStatus> RequestCodeAsync(
        string email,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalizedEmail = email.Trim().ToUpperInvariant();
        if (normalizedEmail.Length == 0)
            return PasswordResetRequestStatus.Accepted;

        var emailKey = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(normalizedEmail)));
        var cooldownKey = $"PasswordResetCooldown:{emailKey}";
        if (_cache.TryGetValue(cooldownKey, out _))
            return PasswordResetRequestStatus.Accepted;

        _cache.Set(cooldownKey, true, RequestCooldown);
        var user = await _userManager.FindByEmailAsync(email.Trim());
        if (user == null)
            return PasswordResetRequestStatus.Accepted;

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        var cacheKey = GetCodeCacheKey(user.Id);
        var expiresAt = DateTimeOffset.UtcNow.Add(CodeLifetime);
        _cache.Set(
            cacheKey,
            new PasswordResetCodeState(_otpHasher.Hash(code), resetToken, expiresAt, 0),
            expiresAt);

        var body = $"""
            <p>Chào {WebUtility.HtmlEncode(user.HoTen)},</p>
            <p>Mã xác minh để đặt lại mật khẩu EduTech của bạn là:</p>
            <p style="font-size:24px;font-weight:bold;letter-spacing:6px">{code}</p>
            <p>Mã có hiệu lực trong 10 phút. Nếu bạn không yêu cầu, hãy bỏ qua email này.</p>
            """;

        try
        {
            await _emailService.SendEmailAsync(
                user.Email!,
                "Mã khôi phục mật khẩu EduTech",
                body,
                cancellationToken);
            return PasswordResetRequestStatus.Accepted;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _cache.Remove(cacheKey);
            throw;
        }
        catch (Exception exception)
        {
            _cache.Remove(cacheKey);
            _logger.LogError(
                exception,
                "Unable to send password reset code for user {UserId}.",
                user.Id);
            return PasswordResetRequestStatus.EmailUnavailable;
        }
    }

    public async Task<PasswordResetResult> ResetPasswordAsync(
        string email,
        string code,
        string newPassword,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await _userManager.FindByEmailAsync(email.Trim());
        if (user == null)
            return Result(PasswordResetStatus.InvalidCode);

        var cacheKey = GetCodeCacheKey(user.Id);
        if (!_cache.TryGetValue(cacheKey, out PasswordResetCodeState? state) ||
            state == null ||
            state.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _cache.Remove(cacheKey);
            return Result(PasswordResetStatus.InvalidCode);
        }

        var suppliedHash = _otpHasher.Hash(code);
        if (!CryptographicOperations.FixedTimeEquals(state.CodeHash, suppliedHash))
        {
            var attempts = state.FailedAttempts + 1;
            if (attempts >= MaximumCodeAttempts)
            {
                _cache.Remove(cacheKey);
            }
            else
            {
                _cache.Set(
                    cacheKey,
                    state with { FailedAttempts = attempts },
                    state.ExpiresAt);
            }

            return Result(PasswordResetStatus.InvalidCode);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var resetResult = await _userManager.ResetPasswordAsync(
            user,
            state.ResetToken,
            newPassword);
        if (resetResult.Succeeded)
        {
            _cache.Remove(cacheKey);
            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);
            return Result(PasswordResetStatus.Succeeded);
        }

        if (resetResult.Errors.Any(error => error.Code == "InvalidToken"))
        {
            _cache.Remove(cacheKey);
            return Result(PasswordResetStatus.InvalidCode);
        }

        return new PasswordResetResult(
            PasswordResetStatus.PasswordRejected,
            resetResult.Errors.Select(error => error.Description).ToArray());
    }

    private static string GetCodeCacheKey(string userId) =>
        $"PasswordResetCode:{userId}";

    private static PasswordResetResult Result(PasswordResetStatus status) =>
        new(status, Array.Empty<string>());

    private sealed record PasswordResetCodeState(
        byte[] CodeHash,
        string ResetToken,
        DateTimeOffset ExpiresAt,
        int FailedAttempts);
}
