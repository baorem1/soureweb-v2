using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WebKhoaHoc.Models.Api;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Controllers;

/// <summary>Endpoints xác thực dành cho ứng dụng mobile.</summary>
[ApiController]
[Route("api/mobile/auth")]
[EnableRateLimiting("auth-email")]
public sealed class MobileAuthController : ControllerBase
{
    private readonly IMobileRegistrationService _registrationService;
    private readonly IMobileLoginService _loginService;
    private readonly IMobileGoogleLoginService _googleLoginService;
    private readonly IPasswordResetService _passwordResetService;

    public MobileAuthController(
        IMobileRegistrationService registrationService,
        IMobileLoginService loginService,
        IMobileGoogleLoginService googleLoginService,
        IPasswordResetService passwordResetService)
    {
        _registrationService = registrationService;
        _loginService = loginService;
        _googleLoginService = googleLoginService;
        _passwordResetService = passwordResetService;
    }

    /// <summary>Đăng nhập học viên và cấp access token dùng trong ứng dụng mobile.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(MobileLoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status423Locked)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<MobileLoginResponse>> Login(
        [FromBody] MobileLoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _loginService.LoginAsync(request, cancellationToken);
        return result.Status switch
        {
            MobileLoginStatus.Succeeded => Ok(result.Response),
            MobileLoginStatus.LockedOut => StatusCode(StatusCodes.Status423Locked, new ProblemDetails
            {
                Status = StatusCodes.Status423Locked,
                Title = "Tài khoản tạm khóa",
                Detail = "Bạn đã nhập sai nhiều lần. Vui lòng thử lại sau 15 phút."
            }),
            MobileLoginStatus.TokenNotConfigured => StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new ProblemDetails
                {
                    Status = StatusCodes.Status503ServiceUnavailable,
                    Title = "Đăng nhập mobile chưa được cấu hình",
                    Detail = "Vui lòng liên hệ quản trị viên."
                }),
            _ => Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Đăng nhập không thành công",
                Detail = "Email hoặc mật khẩu không chính xác."
            })
        };
    }

    /// <summary>Xác minh Google ID token và đăng nhập học viên trên ứng dụng mobile.</summary>
    [HttpPost("google")]
    [ProducesResponseType(typeof(MobileLoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<MobileLoginResponse>> GoogleLogin(
        [FromBody] MobileGoogleLoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _googleLoginService.LoginAsync(request, cancellationToken);
        return result.Status switch
        {
            MobileGoogleLoginStatus.Succeeded => Ok(result.Response),
            MobileGoogleLoginStatus.NotConfigured => StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new ProblemDetails
                {
                    Status = StatusCodes.Status503ServiceUnavailable,
                    Title = "Đăng nhập Google mobile chưa được cấu hình",
                    Detail = "Quản trị viên cần cấu hình OAuth client ID."
                }),
            MobileGoogleLoginStatus.InvalidGoogleToken => Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Xác minh Google không thành công",
                Detail = "Không xác minh được tài khoản Google. Vui lòng thử lại."
            }),
            _ => Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Không thể hoàn tất đăng nhập Google",
                detail: "Vui lòng thử lại sau.")
        };
    }

    /// <summary>Tạo tài khoản học viên có thể đăng nhập ngay.</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(MobileRegisterResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<MobileRegisterResponse>> Register(
        [FromBody] MobileRegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _registrationService.RegisterAsync(
            request,
            cancellationToken);

        return result.Status switch
        {
            MobileRegistrationStatus.Created => Accepted(new MobileRegisterResponse(
                "Đăng ký thành công. Bạn có thể đăng nhập ngay.",
                EmailConfirmationRequired: false)),
            MobileRegistrationStatus.EmailAlreadyExists => Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Email đã được sử dụng",
                Detail = "Email này đã có tài khoản. Hãy đăng nhập hoặc dùng email khác."
            }),
            MobileRegistrationStatus.ValidationFailed => BadRequest(
                new ValidationProblemDetails(new Dictionary<string, string[]>
                {
                    ["registration"] = result.Errors.ToArray()
                })
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Thông tin đăng ký chưa hợp lệ."
                }),
            _ => Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Không thể hoàn tất đăng ký",
                detail: "Vui lòng thử lại sau.")
        };
    }

    /// <summary>Gửi mã OTP khôi phục mật khẩu đến email của tài khoản.</summary>
    [HttpPost("forgot-password")]
    [ProducesResponseType(typeof(PasswordResetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<PasswordResetResponse>> ForgotPassword(
        [FromBody] PasswordResetCodeRequest request,
        CancellationToken cancellationToken)
    {
        var status = await _passwordResetService.RequestCodeAsync(
            request.Email,
            cancellationToken);
        if (status == PasswordResetRequestStatus.EmailUnavailable)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Chưa gửi được mã khôi phục",
                Detail = "Vui lòng thử lại sau."
            });
        }

        return Ok(new PasswordResetResponse(
            "Nếu email đã đăng ký, mã khôi phục sẽ được gửi đến hộp thư."));
    }

    /// <summary>Xác minh mã OTP và đặt mật khẩu mới.</summary>
    [HttpPost("reset-password")]
    [ProducesResponseType(typeof(PasswordResetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PasswordResetResponse>> ResetPassword(
        [FromBody] PasswordResetCompletionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _passwordResetService.ResetPasswordAsync(
            request.Email,
            request.Code,
            request.NewPassword,
            cancellationToken);
        return result.Status switch
        {
            PasswordResetStatus.Succeeded => Ok(new PasswordResetResponse(
                "Đổi mật khẩu thành công. Vui lòng đăng nhập bằng mật khẩu mới.")),
            PasswordResetStatus.PasswordRejected => BadRequest(
                new ValidationProblemDetails(new Dictionary<string, string[]>
                {
                    ["newPassword"] = result.Errors.ToArray()
                })
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Mật khẩu mới chưa hợp lệ."
                }),
            _ => BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Mã xác minh không hợp lệ",
                Detail = "Mã không đúng, đã hết hạn hoặc cần yêu cầu mã mới."
            })
        };
    }
}
