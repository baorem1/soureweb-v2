using Microsoft.AspNetCore.Identity;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.Api;

namespace WebKhoaHoc.Services;

public sealed class MobileRegistrationService : IMobileRegistrationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<MobileRegistrationService> _logger;

    public MobileRegistrationService(
        UserManager<ApplicationUser> userManager,
        ILogger<MobileRegistrationService> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<MobileRegistrationResult> RegisterAsync(
        MobileRegisterRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = request.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) != null)
        {
            return Result(MobileRegistrationStatus.EmailAlreadyExists);
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            HoTen = request.FullName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            NgayTao = DateTime.Now,
            AnhDaiDien = ApplicationUser.DefaultAvatarUrl
        };

        cancellationToken.ThrowIfCancellationRequested();
        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var duplicateEmail = createResult.Errors.Any(error =>
                error.Code is "DuplicateEmail" or "DuplicateUserName");
            return duplicateEmail
                ? Result(MobileRegistrationStatus.EmailAlreadyExists)
                : new MobileRegistrationResult(
                    MobileRegistrationStatus.ValidationFailed,
                    createResult.Errors.Select(error => error.Description).ToArray());
        }

        cancellationToken.ThrowIfCancellationRequested();
        var roleResult = await _userManager.AddToRoleAsync(user, "Student");
        if (!roleResult.Succeeded)
        {
            _logger.LogError(
                "Unable to assign the Student role to newly registered mobile user {UserId}: {Errors}",
                user.Id,
                string.Join("; ", roleResult.Errors.Select(error => error.Code)));
            await DeleteIncompleteUserAsync(user);
            return Result(MobileRegistrationStatus.Failed);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var claimsResult = await _userManager.AddClaimsAsync(user,
        [
            new System.Security.Claims.Claim("HoTen", user.HoTen),
            new System.Security.Claims.Claim("AnhDaiDien", user.AnhDaiDien ?? string.Empty)
        ]);
        if (!claimsResult.Succeeded)
        {
            _logger.LogError(
                "Unable to add profile claims to newly registered mobile user {UserId}: {Errors}",
                user.Id,
                string.Join("; ", claimsResult.Errors.Select(error => error.Code)));
            await DeleteIncompleteUserAsync(user);
            return Result(MobileRegistrationStatus.Failed);
        }

        return Result(MobileRegistrationStatus.Created);
    }

    private async Task DeleteIncompleteUserAsync(ApplicationUser user)
    {
        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            _logger.LogError(
                "Unable to remove incomplete mobile account {UserId}: {Errors}",
                user.Id,
                string.Join("; ", result.Errors.Select(error => error.Code)));
        }
    }

    private static MobileRegistrationResult Result(MobileRegistrationStatus status) =>
        new(status, Array.Empty<string>());
}
