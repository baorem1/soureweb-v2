using Microsoft.AspNetCore.Identity;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.Api;

namespace WebKhoaHoc.Services;

public sealed class MobileLoginService : IMobileLoginService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IMobileAccessTokenService _tokenService;

    public MobileLoginService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IMobileAccessTokenService tokenService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
    }

    public async Task<MobileLoginResult> LoginAsync(
        MobileLoginRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user == null)
        {
            return new MobileLoginResult(MobileLoginStatus.InvalidCredentials, null);
        }

        if (!user.LockoutEnabled)
        {
            var enableLockoutResult = await _userManager.SetLockoutEnabledAsync(user, true);
            if (!enableLockoutResult.Succeeded)
            {
                return new MobileLoginResult(MobileLoginStatus.InvalidCredentials, null);
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        var signInResult = await _signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            return new MobileLoginResult(MobileLoginStatus.LockedOut, null);
        }

        if (signInResult.IsNotAllowed)
        {
            return new MobileLoginResult(MobileLoginStatus.InvalidCredentials, null);
        }

        if (!signInResult.Succeeded)
        {
            return new MobileLoginResult(MobileLoginStatus.InvalidCredentials, null);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var roles = await _userManager.GetRolesAsync(user);
        var token = _tokenService.CreateToken(user, roles);
        return token == null
            ? new MobileLoginResult(MobileLoginStatus.TokenNotConfigured, null)
            : new MobileLoginResult(MobileLoginStatus.Succeeded, token);
    }
}
