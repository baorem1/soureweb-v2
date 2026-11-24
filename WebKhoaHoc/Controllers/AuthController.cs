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
using System.Net;
using System.Net.Mail;

namespace WebKhoaHoc.Controllers
{
	public class AuthController : Controller
	{
		private readonly UserManager<ApplicationUser> _userManager;
		private readonly SignInManager<ApplicationUser> _signInManager;
		private readonly IEmailService _emailService;
		private readonly IConfiguration _configuration;
		private readonly ILogger<AuthController> _logger;

		public AuthController(
			UserManager<ApplicationUser> userManager,
			SignInManager<ApplicationUser> signInManager,
			IEmailService emailService,
			IConfiguration configuration,
			ILogger<AuthController> logger)
		{
			_userManager = userManager;
			_signInManager = signInManager;
			_emailService = emailService;
			_configuration = configuration;
			_logger = logger;
		}

		// ==========================================
		// 1. ĐĂNG NHẬP THƯỜNG
		// ==========================================
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Login(LoginViewModel model)
		{
			if (!ModelState.IsValid) return RedirectToAction("Index", "Home");

			var user = await _userManager.FindByEmailAsync(model.Email);
			if (user == null)
			{
				TempData["Error"] = "Email hoặc mật khẩu không chính xác.";
				return RedirectToAction("Index", "Home");
			}

			var result = await _signInManager.PasswordSignInAsync(user, model.MatKhau, model.RememberMe, lockoutOnFailure: true);

			if (!result.Succeeded)
			{
				TempData["Error"] = result.IsLockedOut
					? "Tài khoản tạm khóa do đăng nhập sai nhiều lần. Vui lòng thử lại sau 15 phút."
					: result.IsNotAllowed
						? "Vui lòng xác nhận email trước khi đăng nhập."
						: "Email hoặc mật khẩu không chính xác.";
				return RedirectToAction("Index", "Home");
			}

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
			if (!ModelState.IsValid) return RedirectToAction("Index", "Home");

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
				AnhDaiDien = ""
			};

			var result = await _userManager.CreateAsync(newUser, model.MatKhau);

			if (result.Succeeded)
			{
				var roleResult = await _userManager.AddToRoleAsync(newUser, "Student");
				if (!roleResult.Succeeded)
				{
					await DeleteUnconfirmedUserAsync(newUser);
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
					await DeleteUnconfirmedUserAsync(newUser);
					TempData["Error"] = "Không thể hoàn tất đăng ký. Vui lòng thử lại sau.";
					return RedirectToAction("Index", "Home");
				}

				var token = await _userManager.GenerateEmailConfirmationTokenAsync(newUser);
				var confirmationUrl = Url.Action(
					nameof(ConfirmEmail),
					"Auth",
					new { userId = newUser.Id, token },
					Request.Scheme);
				if (confirmationUrl == null)
				{
					await DeleteUnconfirmedUserAsync(newUser);
					TempData["Error"] = "Không thể tạo liên kết xác nhận. Vui lòng thử lại sau.";
					return RedirectToAction("Index", "Home");
				}
				var body = $"""
					<p>Chào {WebUtility.HtmlEncode(newUser.HoTen)},</p>
					<p>Vui lòng xác nhận địa chỉ email để kích hoạt tài khoản EduTech.</p>
					<p><a href="{WebUtility.HtmlEncode(confirmationUrl)}">Xác nhận email</a></p>
					""";

				try
				{
					await _emailService.SendEmailAsync(newUser.Email!, "Xác nhận tài khoản EduTech", body);
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Unable to send email confirmation for newly registered user {UserId}.", newUser.Id);
					await DeleteUnconfirmedUserAsync(newUser);
					TempData["Error"] = "Không gửi được email xác nhận. Vui lòng thử đăng ký lại sau.";
					return RedirectToAction("Index", "Home");
				}

				TempData["Success"] = "Đăng ký thành công. Vui lòng mở email để xác nhận tài khoản trước khi đăng nhập.";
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
		public async Task<IActionResult> ForgotPassword(string email)
		{
			if (string.IsNullOrWhiteSpace(email))
			{
				TempData["Error"] = "Vui lòng nhập email hợp lệ.";
				return RedirectToAction("Index", "Home");
			}

			var user = await _userManager.FindByEmailAsync(email);
			if (user == null || !user.EmailConfirmed)
			{
				TempData["Success"] = "Nếu email đã đăng ký và được xác nhận, hướng dẫn khôi phục sẽ được gửi đến hộp thư.";
				return RedirectToAction("Index", "Home");
			}

			var token = await _userManager.GeneratePasswordResetTokenAsync(user);
			var resetUrl = Url.Action(
				nameof(ResetPassword),
				"Auth",
				new { email = user.Email, token },
				Request.Scheme);
			if (resetUrl == null)
			{
				_logger.LogError("Unable to create password reset URL for user {UserId}.", user.Id);
				TempData["Error"] = "Không thể tạo liên kết khôi phục. Vui lòng thử lại sau.";
				return RedirectToAction("Index", "Home");
			}
			var body = $"""
				<p>Chào {WebUtility.HtmlEncode(user.HoTen)},</p>
				<p>Bạn vừa yêu cầu đặt lại mật khẩu EduTech.</p>
				<p><a href="{WebUtility.HtmlEncode(resetUrl)}">Đặt lại mật khẩu</a></p>
				<p>Nếu bạn không yêu cầu, hãy bỏ qua email này.</p>
				""";

			try
			{
				await _emailService.SendEmailAsync(user.Email!, "Đặt lại mật khẩu EduTech", body);
				TempData["Success"] = "Nếu email đã đăng ký và được xác nhận, hướng dẫn khôi phục sẽ được gửi đến hộp thư.";
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Unable to send password reset email for user {UserId}.", user.Id);
				TempData["Error"] = "Không gửi được email khôi phục. Vui lòng thử lại sau.";
			}

			return RedirectToAction("Index", "Home");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		[EnableRateLimiting("auth-email")]
		public async Task<IActionResult> ResendConfirmationEmail(string email)
		{
			const string responseMessage =
				"Nếu email đã đăng ký và chưa được xác nhận, hướng dẫn xác nhận sẽ được gửi đến hộp thư.";

			if (string.IsNullOrWhiteSpace(email))
			{
				TempData["Error"] = "Vui lòng nhập email hợp lệ.";
				return RedirectToAction("Index", "Home");
			}

			var user = await _userManager.FindByEmailAsync(email.Trim());
			if (user == null || user.EmailConfirmed)
			{
				TempData["Success"] = responseMessage;
				return RedirectToAction("Index", "Home");
			}

			var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
			var confirmationUrl = Url.Action(
				nameof(ConfirmEmail),
				"Auth",
				new { userId = user.Id, token },
				Request.Scheme);
			if (confirmationUrl == null)
			{
				_logger.LogError("Unable to create email confirmation URL for user {UserId}.", user.Id);
				TempData["Error"] = "Không thể tạo liên kết xác nhận. Vui lòng thử lại sau.";
				return RedirectToAction("Index", "Home");
			}

			var body = $"""
				<p>Chào {WebUtility.HtmlEncode(user.HoTen)},</p>
				<p>Bạn đã yêu cầu gửi lại liên kết xác nhận tài khoản EduTech.</p>
				<p><a href="{WebUtility.HtmlEncode(confirmationUrl)}">Xác nhận email</a></p>
				<p>Nếu bạn không yêu cầu email này, hãy bỏ qua.</p>
				""";

			try
			{
				await _emailService.SendEmailAsync(user.Email!, "Xác nhận tài khoản EduTech", body);
				TempData["Success"] = responseMessage;
			}
			catch (Exception exception) when (
				exception is SmtpException ||
				exception is InvalidOperationException)
			{
				_logger.LogError(exception, "Unable to resend email confirmation for user {UserId}.", user.Id);
				TempData["Error"] = "Không gửi được email xác nhận lúc này. Vui lòng thử lại sau.";
			}

			return RedirectToAction("Index", "Home");
		}

		// ==========================================
		// 5. ĐẶT LẠI MẬT KHẨU
		// ==========================================
		[HttpGet]
		public IActionResult ResetPassword(string email, string token)
		{
			if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
				return RedirectToAction("Index", "Home");

			Response.Headers["Cache-Control"] = "no-store";
			Response.Headers["Referrer-Policy"] = "no-referrer";
			return View();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> ResetPassword(string email, string token, string matkhau_moi, string xacnhan_matkhau)
		{
			if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token) || matkhau_moi != xacnhan_matkhau)
			{
				TempData["Error"] = "Liên kết không hợp lệ hoặc mật khẩu xác nhận không khớp.";
				return RedirectToAction("Index", "Home");
			}

			var user = await _userManager.FindByEmailAsync(email);
			if (user != null && user.EmailConfirmed)
			{
				var result = await _userManager.ResetPasswordAsync(user, token, matkhau_moi);
				if (result.Succeeded)
				{
					TempData["Success"] = "Đổi mật khẩu thành công. Vui lòng đăng nhập lại.";
					return RedirectToAction("Index", "Home");
				}

				TempData["Error"] = string.Join("; ", result.Errors.Select(error => error.Description));
				return RedirectToAction("Index", "Home");
			}

			TempData["Error"] = "Liên kết không hợp lệ hoặc đã hết hạn.";
			return RedirectToAction("Index", "Home");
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

		private async Task DeleteUnconfirmedUserAsync(ApplicationUser user)
		{
			var result = await _userManager.DeleteAsync(user);
			if (!result.Succeeded)
				throw new InvalidOperationException("Không thể dọn tài khoản chưa xác nhận sau khi đăng ký thất bại.");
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
			var properties = new AuthenticationProperties { RedirectUri = redirectUrl };
			return Challenge(properties, "Google");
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

			var info = await HttpContext.AuthenticateAsync(GoogleDefaults.AuthenticationScheme);

			if (!info.Succeeded)
			{
				TempData["Error"] = "Đăng nhập Google thất bại.";
				return RedirectToAction("Index", "Home");
			}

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
					AnhDaiDien = pictureUrl ?? "", // Lưu ảnh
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
					await DeleteUnconfirmedUserAsync(user);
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

			TempData["Success"] = "Đăng nhập bằng Google thành công!";

			if (await _userManager.IsInRoleAsync(user, "Admin"))
				return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

			return RedirectToAction("Index", "Home");
		}
	}
}