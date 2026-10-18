using WebKhoaHoc.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.ViewModels;

namespace WebKhoaHoc.Controllers
{
	public class AuthController : Controller
	{
		private readonly UserManager<ApplicationUser> _userManager;
		private readonly SignInManager<ApplicationUser> _signInManager;
		private readonly IEmailService _emailService;

		private static Dictionary<string, (string Otp, DateTime Expire)> _otpStorage = new();

		public AuthController(
			UserManager<ApplicationUser> userManager,
			SignInManager<ApplicationUser> signInManager,
			IEmailService emailService)
		{
			_userManager = userManager;
			_signInManager = signInManager;
			_emailService = emailService;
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

			var result = await _signInManager.PasswordSignInAsync(user, model.MatKhau, model.RememberMe, lockoutOnFailure: false);

			if (!result.Succeeded)
			{
				TempData["Error"] = "Email hoặc mật khẩu không chính xác.";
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
				await _userManager.AddToRoleAsync(newUser, "Student");

				await _userManager.AddClaimsAsync(newUser, new List<Claim>
				{
					new Claim("HoTen", newUser.HoTen),
					new Claim("AnhDaiDien", newUser.AnhDaiDien)
				});

				TempData["Success"] = "Đăng ký tài khoản thành công! Vui lòng đăng nhập.";
				return RedirectToAction("Index", "Home");
			}

			var errors = string.Join("<br>", result.Errors.Select(e => e.Description));
			TempData["Error"] = "Lỗi đăng ký: " + errors;
			return RedirectToAction("Index", "Home");
		}

		// ==========================================
		// 3. ĐĂNG XUẤT
		// ==========================================
		[HttpGet]
		public async Task<IActionResult> Logout()
		{
			await _signInManager.SignOutAsync();
			return RedirectToAction("Index", "Home");
		}

		// ==========================================
		// 4. QUÊN MẬT KHẨU (GỬI OTP)
		// ==========================================
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> ForgotPassword(string email)
		{
			var user = await _userManager.FindByEmailAsync(email);
			if (user == null)
			{
				TempData["Error"] = "Email này không tồn tại trong hệ thống.";
				return RedirectToAction("Index", "Home");
			}

			var random = new Random();
			var otpCode = random.Next(100000, 999999).ToString();
			_otpStorage[email] = (otpCode, DateTime.Now.AddMinutes(5));

			string body = $@"
                <div style='font-family: Arial, sans-serif; padding: 20px; background: #f8f9fa; border-radius: 10px; max-width: 600px; margin: auto;'>
                    <h3 style='color: #0d6efd;'>Chào {user.HoTen},</h3>
                    <p>Bạn vừa yêu cầu khôi phục mật khẩu tài khoản EduTech.</p>
                    <div style='text-align: center; margin: 20px 0;'>
                        <p>Mã xác nhận (OTP) của bạn là:</p>
                        <b style='font-size: 32px; color: #dc3545; letter-spacing: 5px; background: #ffe5e5; padding: 10px 20px; border-radius: 8px;'>{otpCode}</b>
                    </div>
                    <p><i>Vui lòng không chia sẻ mã này cho bất kỳ ai. Mã này sẽ hết hạn sau 5 phút.</i></p>
                </div>";

			try
			{
				await _emailService.SendEmailAsync(email, "Mã xác nhận khôi phục mật khẩu - EduTech", body);
				TempData["ShowResetModal"] = "true";
				TempData["ResetEmail"] = email;
				TempData["Success"] = "Đã gửi mã OTP thành công! Vui lòng kiểm tra hộp thư email của bạn.";
			}
			catch (Exception ex)
			{
				TempData["Error"] = "Lỗi gửi email! Chi tiết: " + ex.Message;
			}

			return RedirectToAction("Index", "Home");
		}

		// ==========================================
		// 5. ĐỔI MẬT KHẨU BẰNG OTP
		// ==========================================
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> ResetPassword(string otp, string matkhau_moi, string xacnhan_matkhau)
		{
			var email = Request.Form["email_reset"].ToString();

			if (string.IsNullOrEmpty(email) || matkhau_moi != xacnhan_matkhau)
			{
				TempData["Error"] = "Dữ liệu không hợp lệ hoặc mật khẩu không khớp.";
				return RedirectToAction("Index", "Home");
			}

			if (_otpStorage.TryGetValue(email, out var data))
			{
				if (data.Expire < DateTime.Now || data.Otp != otp)
				{
					_otpStorage.Remove(email);
					TempData["Error"] = "Mã OTP không chính xác hoặc đã hết hạn.";
					return RedirectToAction("Index", "Home");
				}

				var user = await _userManager.FindByEmailAsync(email);
				if (user != null)
				{
					await _userManager.RemovePasswordAsync(user);
					await _userManager.AddPasswordAsync(user, matkhau_moi);

					_otpStorage.Remove(email);
					TempData["Success"] = "Đổi mật khẩu thành công! Vui lòng đăng nhập lại.";
					return RedirectToAction("Index", "Home");
				}
			}

			TempData["Error"] = "Mã OTP không hợp lệ hoặc đã hết hạn.";
			return RedirectToAction("Index", "Home");
		}

		// ==========================================
		// 6. ĐĂNG NHẬP GOOGLE
		// ==========================================
		[HttpGet]
		public IActionResult GoogleLogin()
		{
			var redirectUrl = Url.Action("GoogleResponse", "Auth", null, Request.Scheme);
			var properties = new AuthenticationProperties { RedirectUri = redirectUrl };
			return Challenge(properties, "Google");
		}

		[HttpGet]
		public async Task<IActionResult> GoogleResponse()
		{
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
					NgayTao = DateTime.Now
				};

				var createResult = await _userManager.CreateAsync(user);
				if (createResult.Succeeded)
				{
					await _userManager.AddToRoleAsync(user, "Student");
				}
			}
			else
			{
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