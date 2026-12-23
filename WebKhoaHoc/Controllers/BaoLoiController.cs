using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebKhoaHoc.Data;
using WebKhoaHoc.Helpers;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Controllers
{
    [Authorize]
    public class BaoLoiController : Controller
    {
        private const long MaxImageSize = 5 * 1024 * 1024;
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public BaoLoiController(
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(MaxImageSize + 128 * 1024)]
        public async Task<IActionResult> Gui(
            string loaiLoi,
            string moTa,
            string? urlTrang,
            IFormFile? anhDinhKem)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var description = moTa?.Trim() ?? string.Empty;
            if (description.Length < 10)
            {
                TempData["Error"] = "Vui lòng mô tả lỗi tối thiểu 10 ký tự.";
                return RedirectToReferer();
            }
            if (description.Length > 2000)
            {
                TempData["Error"] = "Mô tả lỗi không được vượt quá 2000 ký tự.";
                return RedirectToReferer();
            }

            string? imageUrl = null;
            if (anhDinhKem != null)
            {
                if (anhDinhKem.Length > MaxImageSize)
                {
                    TempData["Error"] = "Ảnh đính kèm vượt quá 5 MB.";
                    return RedirectToReferer();
                }

                var upload = await UploadFileValidator.ValidateImageAsync(anhDinhKem, MaxImageSize);
                if (!upload.IsValid)
                {
                    TempData["Error"] = upload.Error;
                    return RedirectToReferer();
                }

                var directory = Path.Combine(_environment.ContentRootPath, "App_Data", "bug-reports");
                Directory.CreateDirectory(directory);
                var fileName = Guid.NewGuid().ToString("N") + upload.Extension;
                await System.IO.File.WriteAllBytesAsync(Path.Combine(directory, fileName), upload.Bytes!);
                imageUrl = "/BaoLoi/Image/" + fileName;
            }

            _context.BaoLois.Add(new BaoLoi
            {
                UserId = user.Id,
                LoaiLoi = string.IsNullOrWhiteSpace(loaiLoi) ? "Gặp vấn đề" : loaiLoi.Trim(),
                MoTa = description,
                UrlTrang = string.IsNullOrWhiteSpace(urlTrang) ? null : urlTrang.Trim(),
                AnhDinhKem = imageUrl,
                TrangThai = TrangThaiBaoLoi.DangXuLy,
                UuTien = UuTienBaoLoi.BinhThuong,
                NgayTao = DateTime.Now,
                NgayCapNhat = DateTime.Now
            });
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã gửi báo lỗi. Quản trị viên sẽ xem và phản hồi bạn.";
            return RedirectToReferer();
        }

        private IActionResult RedirectToReferer()
        {
            var referer = Request.Headers["Referer"].ToString();
            return Url.IsLocalUrl(referer) ? Redirect(referer) : Redirect("/");
        }

        [AllowAnonymous]
        [HttpGet("BaoLoi/Image/{fileName}")]
        public IActionResult Image(string fileName)
        {
            if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(fileName), "N", out _))
                return NotFound();

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            if (extension is not (".jpg" or ".png" or ".webp"))
                return NotFound();

            var path = Path.Combine(_environment.ContentRootPath, "App_Data", "bug-reports", fileName);
            if (!System.IO.File.Exists(path)) return NotFound();

            var contentType = extension switch
            {
                ".jpg" => "image/jpeg",
                ".png" => "image/png",
                _ => "image/webp"
            };
            return PhysicalFile(path, contentType);
        }
    }
}
