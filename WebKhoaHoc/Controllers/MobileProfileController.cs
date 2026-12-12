using System.IdentityModel.Tokens.Jwt;
using WebKhoaHoc.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using WebKhoaHoc.Models.Api;
using WebKhoaHoc.Models;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Controllers;

/// <summary>API hồ sơ dành cho ứng dụng mobile.</summary>
[ApiController]
[Route("api/mobile/profile")]
[Authorize(AuthenticationSchemes = MobileAuthDefaults.BearerScheme)]
public sealed class MobileProfileController : ControllerBase
{
    private readonly IMobileProfileService _profileService;

    public MobileProfileController(IMobileProfileService profileService)
    {
        _profileService = profileService;
    }

    /// <summary>Lấy hồ sơ của tài khoản hiện đang đăng nhập.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(MobileProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MobileProfileResponse>> GetProfile(
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var profile = await _profileService.GetProfileAsync(
            userId,
            User.IsInRole("Admin"),
            cancellationToken);

        return profile is null ? NotFound() : Ok(profile);
    }

    /// <summary>Cập nhật họ tên, số điện thoại, ngày sinh và ảnh đại diện.</summary>
    [HttpPut]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(MobileProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [RequestSizeLimit(UploadFileValidator.MaxImageSize + 128 * 1024)]
    public async Task<ActionResult<MobileProfileResponse>> UpdateProfile(
        [FromForm] string fullName,
        [FromForm] string? phoneNumber,
        [FromForm] DateOnly? birthDate,
        IFormFile? avatar,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var request = new UpdateMobileProfileRequest
        {
            FullName = fullName,
            PhoneNumber = phoneNumber,
            BirthDate = birthDate
        };

        try
        {
            var profile = await _profileService.UpdateProfileAsync(
                userId,
                User.IsInRole("Admin"),
                request,
                avatar,
                cancellationToken);
            return profile is null ? NotFound() : Ok(profile);
        }
        catch (ArgumentException error)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Thông tin hồ sơ không hợp lệ",
                Detail = error.Message
            });
        }
    }

    /// <summary>Đổi mật khẩu khi đã đăng nhập bằng mật khẩu hiện tại.</summary>
    [HttpPut("password")]
    [ProducesResponseType(typeof(PasswordResetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangeMobilePasswordRequest request,
        [FromServices] Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> userManager,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var user = await userManager.FindByIdAsync(userId);
        if (user == null)
            return NotFound();

        if (request.NewPassword != request.ConfirmPassword)
        {
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    ["confirmPassword"] = ["Mật khẩu xác nhận không khớp."]
                })
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Mật khẩu xác nhận không khớp."
            });
        }

        var result = await userManager.ChangePasswordAsync(
            user,
            request.CurrentPassword,
            request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = result.Errors
                .Select(error => error.Description)
                .Where(error => !string.IsNullOrWhiteSpace(error))
                .Distinct()
                .ToArray();
            if (errors.Length == 0)
                errors = ["Mật khẩu hiện tại không đúng hoặc mật khẩu mới không hợp lệ."];

            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    ["password"] = errors
                })
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Không thể đổi mật khẩu."
            });
        }

        return Ok(new PasswordResetResponse(
            "Đổi mật khẩu thành công."));
    }
}
