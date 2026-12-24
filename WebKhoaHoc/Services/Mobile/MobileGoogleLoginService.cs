using Google.Apis.Auth;
using Microsoft.AspNetCore.Identity;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.Api;

namespace WebKhoaHoc.Services;

public sealed class MobileGoogleLoginService : IMobileGoogleLoginService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMobileAccessTokenService _accessTokenService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<MobileGoogleLoginService> _logger;

    public MobileGoogleLoginService(
        UserManager<ApplicationUser> userManager,
        IMobileAccessTokenService accessTokenService,
        IConfiguration configuration,
        ILogger<MobileGoogleLoginService> logger)
    {
        _userManager = userManager;
        _accessTokenService = accessTokenService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<MobileGoogleLoginResult> LoginAsync(
        MobileGoogleLoginRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var clientId = _configuration["MobileAuth:GoogleClientId"];
        if (string.IsNullOrWhiteSpace(clientId))
            return Result(MobileGoogleLoginStatus.NotConfigured);

        GoogleJsonWebSignature.Payload payload;
        try
        {
            payload = await GoogleJsonWebSignature.ValidateAsync(
                request.IdToken,
                new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = [clientId]
                });
        }
        catch (InvalidJwtException)
        {
            return Result(MobileGoogleLoginStatus.InvalidGoogleToken);
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (!payload.EmailVerified || string.IsNullOrWhiteSpace(payload.Email))
            return Result(MobileGoogleLoginStatus.InvalidGoogleToken);

        var email = payload.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            var displayName = string.IsNullOrWhiteSpace(payload.Name)
                ? email
                : payload.Name.Trim();
            if (displayName.Length > 100)
                displayName = displayName[..100];

            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                HoTen = displayName,
                AnhDaiDien = payload.Picture?.Length <= 300
                    && !string.IsNullOrWhiteSpace(payload.Picture)
                        ? payload.Picture
                        : ApplicationUser.DefaultAvatarUrl,
                EmailConfirmed = true,
                NgayTao = DateTime.Now
            };

            var createResult = await _userManager.CreateAsync(user);
            if (!createResult.Succeeded)
            {
                var duplicateAccount = createResult.Errors.Any(error =>
                    error.Code is "DuplicateEmail" or "DuplicateUserName");
                if (!duplicateAccount)
                {
                    _logger.LogError(
                        "Unable to create mobile Google account: {Errors}",
                        string.Join("; ", createResult.Errors.Select(error => error.Code)));
                    return Result(MobileGoogleLoginStatus.Failed);
                }

                user = await _userManager.FindByEmailAsync(email);
                if (user == null)
                    return Result(MobileGoogleLoginStatus.Failed);
            }
            else
            {
                var roleResult = await _userManager.AddToRoleAsync(user, "Student");
                if (!roleResult.Succeeded)
                {
                    _logger.LogError(
                        "Unable to assign Student role to mobile Google user {UserId}: {Errors}",
                        user.Id,
                        string.Join("; ", roleResult.Errors.Select(error => error.Code)));
                    await DeleteIncompleteUserAsync(user);
                    return Result(MobileGoogleLoginStatus.Failed);
                }
            }
        }

        var changed = false;
        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(user.AnhDaiDien) &&
            !string.IsNullOrWhiteSpace(payload.Picture) &&
            payload.Picture.Length <= 300)
        {
            user.AnhDaiDien = payload.Picture;
            changed = true;
        }

        if (changed)
        {
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                _logger.LogError(
                    "Unable to update mobile Google account {UserId}: {Errors}",
                    user.Id,
                    string.Join("; ", updateResult.Errors.Select(error => error.Code)));
                return Result(MobileGoogleLoginStatus.Failed);
            }
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Count == 0)
        {
            var roleResult = await _userManager.AddToRoleAsync(user, "Student");
            if (!roleResult.Succeeded)
            {
                _logger.LogError(
                    "Unable to assign Student role to mobile Google user {UserId}: {Errors}",
                    user.Id,
                    string.Join("; ", roleResult.Errors.Select(error => error.Code)));
                return Result(MobileGoogleLoginStatus.Failed);
            }

            roles = await _userManager.GetRolesAsync(user);
        }

        var response = _accessTokenService.CreateToken(user, roles);
        return response == null
            ? Result(MobileGoogleLoginStatus.Failed)
            : new MobileGoogleLoginResult(MobileGoogleLoginStatus.Succeeded, response);
    }

    private async Task DeleteIncompleteUserAsync(ApplicationUser user)
    {
        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            _logger.LogError(
                "Unable to remove incomplete mobile Google account {UserId}: {Errors}",
                user.Id,
                string.Join("; ", result.Errors.Select(error => error.Code)));
        }
    }

    private static MobileGoogleLoginResult Result(MobileGoogleLoginStatus status) =>
        new(status, null);
}
