using WebKhoaHoc.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.ViewModels;
using System.ComponentModel.DataAnnotations;
using WebKhoaHoc.Services.Logging;

namespace WebKhoaHoc.Controllers
{
	public class AuthController : Controller
	{
		private readonly UserManager<ApplicationUser> _userManager;
		private readonly SignInManager<ApplicationUser> _signInManager;
		private readonly IPasswordResetService _passwordResetService;
		private readonly IConfiguration _configuration;
		private readonly ILogger<AuthController> _logger;
		private readonly WebAuditLogWriter _auditLogWriter;

		public AuthController(
			UserManager<ApplicationUser> userManager,
			SignInManager<ApplicationUser> signInManager,
			IPasswordResetService passwordResetService,
			IConfiguration configuration,
			ILogger<AuthController> logger,
			WebAuditLogWriter auditLogWriter)
		{
			_userManager = userManager;
			_signInManager = signInManager;
			_passwordResetService = passwordResetService;
			_configuration = configuration;
			_logger = logger;
			_auditLogWriter = auditLogWriter;
		}

		// ==========================================
		// 1. ĐĂNG NHẬP THƯỜNG
		// ==========================================
		[HttpPost]
		[ValidateAntiForgeryToken]
		[EnableRateLimiting("auth-email")]
		public async Task<IActionResult> Login(LoginViewModel model)
		{
			if (!ModelState.IsValid) return RedirectToAction("Index", "Home");

			var user = await _userManager.FindByEmailAsync(model.Email);
			if (user == null)
			{
				await RecordAuditEventAsync("WebLoginRejected");
				TempData["Error"] = "Email hoặc mật khẩu không chính xác.";
				return RedirectToAction("Index", "Home");
			}

			await EnsureLockoutEnabledAsync(user);
			var result = await _signInManager.PasswordSignInAsync(user, model.MatKhau, model.RememberMe, lockoutOnFailure: true);

			if (!result.Succeeded)
			{
				var eventType = result.IsLockedOut ? "WebLoginLockedOut" : "WebLoginRejected";
				await RecordAuditEventAsync(eventType);
				TempData["Error"] = result.IsLockedOut
					? "Tài khoản tạm khóa do đăng nhập sai nhiều lần. Vui lòng thử lại sau 15 phút."
					: result.IsNotAllowed
						? "Tài khoản chưa đủ điều kiện đăng nhập."
						: "Email hoặc mật khẩu không chính xác.";
				return RedirectToAction("Index", "Home");
			}

			await RecordAuditEventAsync("WebLoginSucceeded", user);
			TempData["Success"] = "Đăng nhập thành công!";

			if (await _userManager.IsInRoleAsync(user, "Admin"))
				return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

			return RedirectToAction("Index", "Home");
		}

		// ==========================================
		// 2. ĐĂNG KÝ TÀI KHOẢN
		// ==========================================
		[HttpPost]
		[ValidateAntiForgeryToken]
		[EnableRateLimiting("auth-email")]
		public async Task<IActionResult> Register(RegisterViewModel model)
		{
			if (!ModelState.IsValid)
			{
				TempData["Error"] = ModelState.ContainsKey(nameof(model.MatKhau))
					? "Mật khẩu phải có ít nhất 6 ký tự."
					: "Vui lòng kiểm tra lại thông tin đăng ký.";
				return RedirectToAction("Index", "Home");
			}

			var checkEmail = await _userManager.FindByEmailAsync(model.Email);
			if (checkEmail != null)
			{
				TempData["Error"] = "Email này đã được sử dụng.";
				return RedirectToAction("Index", "Home");
			}

			var newUser = new ApplicationUser
			{
				UserName = model.Email,
				Email = model.Email,
				HoTen = model.HoTen,
				PhoneNumber = model.SoDienThoai,
				NgayTao = DateTime.Now,
				AnhDaiDien = ApplicationUser.DefaultAvatarUrl
			};

			var result = await _userManager.CreateAsync(newUser, model.MatKhau);

			if (result.Succeeded)
			{
				var roleResult = await _userManager.AddToRoleAsync(newUser, "Student");
				if (!roleResult.Succeeded)
				{
					await DeleteIncompleteUserAsync(newUser);
					TempData["Error"] = "Không thể hoàn tất đăng ký. Vui lòng thử lại sau.";
					return RedirectToAction("Index", "Home");
				}

				var claimsResult = await _userManager.AddClaimsAsync(newUser, new List<Claim>
				{
					new Claim("HoTen", newUser.HoTen),
					new Claim("AnhDaiDien", newUser.AnhDaiDien)
				});
				if (!claimsResult.Succeeded)
				{
					await DeleteIncompleteUserAsync(newUser);
					TempData["Error"] = "Không thể hoàn tất đăng ký. Vui lòng thử lại sau.";
					return RedirectToAction("Index", "Home");
				}

				TempData["Success"] = "Đăng ký thành công. Bạn có thể đăng nhập ngay.";
				return RedirectToAction("Index", "Home");
			}

			var errors = string.Join("; ", result.Errors.Select(e => e.Description));
			TempData["Error"] = "Lỗi đăng ký: " + errors;
			return RedirectToAction("Index", "Home");
		}

		// ==========================================
		// 3. ĐĂNG XUẤT
		// ==========================================
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Logout()
		{
			await _signInManager.SignOutAsync();
			return RedirectToAction("Index", "Home");
		}

		// ==========================================
		// 4. QUÊN MẬT KHẨU
		// ==========================================
		[HttpPost]
		[ValidateAntiForgeryToken]
		[EnableRateLimiting("auth-email")]
		public async Task<IActionResult> ForgotPassword(string email, CancellationToken cancellationToken)
		{
			if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email))
			{
				TempData["Error"] = "Vui lòng nhập email hợp lệ.";
				return RedirectToAction("Index", "Home");
			}

			var status = await _passwordResetService.RequestCodeAsync(email, cancellationToken);
			if (status == PasswordResetRequestStatus.EmailUnavailable)
			{
				TempData["Error"] = "Không gửi được mã khôi phục. Vui lòng thử lại sau.";
				return RedirectToAction("Index", "Home");
			}

			TempData["Success"] = "Nếu email đã đăng ký, mã khôi phục sẽ được gửi đến hộp thư.";
			TempData["PasswordResetEmail"] = email.Trim();
			return RedirectToAction(nameof(ResetPassword));
		}

		[HttpGet]
		public IActionResult ResetPassword()
		{
			var email = TempData["PasswordResetEmail"] as string;
			if (string.IsNullOrWhiteSpace(email))
				return RedirectToAction("Index", "Home");

			Response.Headers["Cache-Control"] = "no-store";
			Response.Headers["Referrer-Policy"] = "no-referrer";
			ViewData["Email"] = email;
			return View();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[EnableRateLimiting("auth-email")]
		public async Task<IActionResult> ResetPassword(
			string email,
			string code,
			string matkhau_moi,
			string xacnhan_matkhau,
			CancellationToken cancellationToken)
		{
			ViewData["Email"] = email;
			Response.Headers["Cache-Control"] = "no-store";
			Response.Headers["Referrer-Policy"] = "no-referrer";
			if (string.IsNullOrWhiteSpace(email) ||
				string.IsNullOrWhiteSpace(code) ||
				string.IsNullOrWhiteSpace(matkhau_moi) ||
				matkhau_moi.Length < 6 ||
				matkhau_moi != xacnhan_matkhau)
			{
				ViewData["RecoveryError"] = "Vui lòng kiểm tra mã và nhập mật khẩu mới gồm ít nhất 6 ký tự, xác nhận chính xác.";
				return View();
			}

			var result = await _passwordResetService.ResetPasswordAsync(
				email,
				code,
				matkhau_moi,
				cancellationToken);
			if (result.Status == PasswordResetStatus.Succeeded)
			{
				TempData["Success"] = "Đổi mật khẩu thành công. Vui lòng đăng nhập lại.";
				return RedirectToAction("Index", "Home");
			}

			ViewData["RecoveryError"] = result.Status == PasswordResetStatus.PasswordRejected
				? string.Join("; ", result.Errors)
				: "Mã không đúng, đã hết hạn hoặc cần yêu cầu mã mới.";
			return View();
		}

		[HttpGet]
		public async Task<IActionResult> ConfirmEmail(string userId, string token)
		{
			if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
			{
				TempData["Error"] = "Liên kết xác nhận không hợp lệ.";
				return RedirectToAction("Index", "Home");
			}

			var user = await _userManager.FindByIdAsync(userId);
			if (user == null)
			{
				TempData["Error"] = "Liên kết xác nhận không hợp lệ hoặc đã hết hạn.";
				return RedirectToAction("Index", "Home");
			}

			var result = await _userManager.ConfirmEmailAsync(user, token);
			TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
				? "Email đã được xác nhận. Bạn có thể đăng nhập."
				: "Liên kết xác nhận không hợp lệ hoặc đã hết hạn.";
			return RedirectToAction("Index", "Home");
		}

		private async Task DeleteIncompleteUserAsync(ApplicationUser user)
		{
			var result = await _userManager.DeleteAsync(user);
			if (!result.Succeeded)
				throw new InvalidOperationException("Không thể dọn tài khoản chưa hoàn tất sau khi đăng ký thất bại.");
		}

		private async Task EnsureLockoutEnabledAsync(ApplicationUser user)
		{
			if (user.LockoutEnabled)
				return;

			var result = await _userManager.SetLockoutEnabledAsync(user, true);
			if (!result.Succeeded)
				throw new InvalidOperationException(
					"Không thể bật cơ chế khóa tài khoản: " +
					string.Join("; ", result.Errors.Select(error => error.Description)));
		}

		// ==========================================
		// 6. ĐĂNG NHẬP GOOGLE
		// ==========================================
		[HttpGet]
		public IActionResult GoogleLogin()
		{
			if (string.IsNullOrWhiteSpace(_configuration["Authentication:Google:ClientId"]) ||
				string.IsNullOrWhiteSpace(_configuration["Authentication:Google:ClientSecret"]))
			{
				TempData["Error"] = "Đăng nhập Google hiện chưa được cấu hình.";
				return RedirectToAction("Index", "Home");
			}

			var redirectUrl = Url.Action("GoogleResponse", "Auth", null, Request.Scheme);
			var properties = _signInManager.ConfigureExternalAuthenticationProperties(
				GoogleDefaults.AuthenticationScheme,
				redirectUrl);
			return Challenge(properties, GoogleDefaults.AuthenticationScheme);
		}

		[HttpGet]
		public async Task<IActionResult> GoogleResponse()
		{
			if (string.IsNullOrWhiteSpace(_configuration["Authentication:Google:ClientId"]) ||
				string.IsNullOrWhiteSpace(_configuration["Authentication:Google:ClientSecret"]))
			{
				TempData["Error"] = "Đăng nhập Google hiện chưa được cấu hình.";
				return RedirectToAction("Index", "Home");
			}

			var info = await _signInManager.GetExternalLoginInfoAsync();

			if (info == null)
			{
				TempData["Error"] = "Đăng nhập Google thất bại.";
				return RedirectToAction("Index", "Home");
			}

			await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

			var claims = info.Principal.Identities.FirstOrDefault()?.Claims;
			var email = claims?.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;
			var fullName = claims?.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value;

			// LẤY ẢNH TỪ CLAIM "picture" (Đã được cấu hình bên Program.cs)
			var pictureUrl = claims?.FirstOrDefault(c => c.Type == "picture")?.Value;

			if (string.IsNullOrEmpty(email))
			{
				TempData["Error"] = "Không lấy được email từ Google.";
				return RedirectToAction("Index", "Home");
			}

			var user = await _userManager.FindByEmailAsync(email);

			if (user == null)
			{
				// Tạo user mới
				user = new ApplicationUser
				{
					UserName = email,
					Email = email,
					HoTen = fullName ?? "Google User",
					AnhDaiDien = string.IsNullOrWhiteSpace(pictureUrl)
						? ApplicationUser.DefaultAvatarUrl
						: pictureUrl,
					NgayTao = DateTime.Now,
					EmailConfirmed = true
				};

				var createResult = await _userManager.CreateAsync(user);
				if (!createResult.Succeeded)
				{
					TempData["Error"] = "Không thể tạo tài khoản Google. Vui lòng thử lại sau.";
					return RedirectToAction("Index", "Home");
				}

				var addRoleResult = await _userManager.AddToRoleAsync(user, "Student");
				if (!addRoleResult.Succeeded)
				{
					await DeleteIncompleteUserAsync(user);
					TempData["Error"] = "Không thể hoàn tất tài khoản Google. Vui lòng thử lại sau.";
					return RedirectToAction("Index", "Home");
				}
			}
			else
			{
				if (!user.EmailConfirmed)
				{
					if (await _userManager.HasPasswordAsync(user))
					{
						var removePasswordResult = await _userManager.RemovePasswordAsync(user);
						if (!removePasswordResult.Succeeded)
						{
							_logger.LogError(
								"Unable to remove the unconfirmed password for Google user {UserId}: {Errors}",
								user.Id,
								string.Join("; ", removePasswordResult.Errors.Select(error => error.Code)));
							TempData["Error"] = "Không thể liên kết tài khoản Google an toàn. Vui lòng thử lại sau.";
							return RedirectToAction("Index", "Home");
						}
					}

					user.EmailConfirmed = true;
					var confirmResult = await _userManager.UpdateAsync(user);
					if (!confirmResult.Succeeded)
					{
						TempData["Error"] = "Không thể xác nhận email Google cho tài khoản này.";
						return RedirectToAction("Index", "Home");
					}
				}

				// Nếu user đã có nhưng chưa có ảnh, cập nhật ảnh từ Google
				if (string.IsNullOrEmpty(user.AnhDaiDien) && !string.IsNullOrEmpty(pictureUrl))
				{
					user.AnhDaiDien = pictureUrl;
					await _userManager.UpdateAsync(user);
				}
			}

			// Xóa claim cũ (nếu có) và thêm claim mới để hiển thị trên Layout
			var existingClaims = await _userManager.GetClaimsAsync(user);
			var oldHoTen = existingClaims.FirstOrDefault(c => c.Type == "HoTen");
			var oldAnh = existingClaims.FirstOrDefault(c => c.Type == "AnhDaiDien");

			if (oldHoTen != null) await _userManager.RemoveClaimAsync(user, oldHoTen);
			if (oldAnh != null) await _userManager.RemoveClaimAsync(user, oldAnh);

			await _userManager.AddClaimsAsync(user, new List<Claim>
			{
				new Claim("HoTen", user.HoTen),
				new Claim("AnhDaiDien", user.AnhDaiDien ?? "")
			});

			// Đăng nhập
			await _signInManager.SignInAsync(user, isPersistent: true);
			await RecordAuditEventAsync("WebGoogleLoginSucceeded", user);

			TempData["Success"] = "Đăng nhập bằng Google thành công!";

			if (await _userManager.IsInRoleAsync(user, "Admin"))
				return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

			return RedirectToAction("Index", "Home");
		}

		[HttpGet]
		public IActionResult GoogleLoginFailed()
		{
			TempData["Error"] = "Đăng nhập Google không hoàn tất. Vui lòng kiểm tra kết nối và thử lại.";
			return RedirectToAction("Index", "Home");
		}

		private async Task RecordAuditEventAsync(string eventType, ApplicationUser? user = null)
		{
			try
			{
				await _auditLogWriter.RecordAsync(
					HttpContext,
					eventType,
					user?.Id,
					user?.UserName,
					StatusCodes.Status302Found);
			}
			catch (Exception exception)
			{
				_logger.LogError(exception, "Could not persist web audit event {EventType}.", eventType);
			}
		}
	}
}