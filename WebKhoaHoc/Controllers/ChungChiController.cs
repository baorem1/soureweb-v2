using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Controllers
{
    public class ChungChiController : Controller
    {
        private readonly IChungChiService _chungChiService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppDbContext _context;

        public ChungChiController(
            IChungChiService chungChiService,
            UserManager<ApplicationUser> userManager,
            AppDbContext context)
        {
            _chungChiService = chungChiService;
            _userManager = userManager;
            _context = context;
        }

        // GET: /ChungChi/Index?khoaHocId=5 hoặc /ChungChi/Index/5 (chỉ học viên sở hữu hoặc Admin)
        [Authorize]
        public async Task<IActionResult> Index(int? khoaHocId, int? id, int? certificateId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (certificateId.HasValue)
            {
                var certificate = await _context.ChungChis
                    .FirstOrDefaultAsync(item => item.Id == certificateId.Value);
                if (certificate == null)
                {
                    return NotFound();
                }

                if (!User.IsInRole("Admin") && certificate.UserId != user.Id)
                {
                    return Forbid();
                }

                ViewBag.BackUrl = User.IsInRole("Admin")
                    ? "/Admin/ChungChi"
                    : "/Profile/ChungChiCuaToi";
                return View(new ChungChiViewModel
                {
                    TenHocVien = certificate.TenHocVien,
                    TenKhoaHoc = certificate.TenKhoaHoc,
                    NgayHoanThanh = certificate.NgayHoanThanh,
                    MaChungChi = certificate.MaChungChi,
                    TrangThai = certificate.TrangThai,
                    LyDoThuHoi = certificate.LyDoThuHoi
                });
            }

            int targetKhoaHocId = khoaHocId ?? id ?? 0;
            if (targetKhoaHocId <= 0)
            {
                return RedirectToAction("KhoaHocCuaToi", "Profile");
            }

            // Lấy chứng nhận của user đối với khóa học này
            var chungChi = await _chungChiService.LayChungChiCuaHocVienAsync(user.Id, targetKhoaHocId);

            // Nếu chưa có, thử kiểm tra và cấp nếu đã hoàn thành 100%
            if (chungChi == null)
            {
                chungChi = await _chungChiService.CapChungChiAsync(user.Id, targetKhoaHocId);
            }

            if (chungChi == null)
            {
                TempData["Error"] = "Bạn chưa hoàn thành toàn bộ khóa học để nhận chứng nhận.";
                return RedirectToAction("Index", "HocTap", new { id = targetKhoaHocId });
            }

            var viewModel = new ChungChiViewModel
            {
                TenHocVien = chungChi.TenHocVien,
                TenKhoaHoc = chungChi.TenKhoaHoc,
                NgayHoanThanh = chungChi.NgayHoanThanh,
                MaChungChi = chungChi.MaChungChi,
                TrangThai = chungChi.TrangThai,
                LyDoThuHoi = chungChi.LyDoThuHoi
            };

            return View(viewModel);
        }

        // GET: /ChungChi/XacThuc hoặc /ChungChi/XacThuc?ma=WKH-2026-XXXXXX (công khai cho mọi người)
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> XacThuc(string? ma)
        {
            var model = new XacThucChungChiViewModel
            {
                MaTraCuu = ma?.Trim()
            };

            if (string.IsNullOrWhiteSpace(ma))
            {
                model.DaTimKiem = false;
                return View(model);
            }

            model.DaTimKiem = true;
            var chungChi = await _chungChiService.XacThucChungChiAsync(ma.Trim());

            if (chungChi != null)
            {
                model.TimThay = true;
                model.TenHocVien = chungChi.TenHocVien;
                model.TenKhoaHoc = chungChi.TenKhoaHoc;
                model.MaChungChi = chungChi.MaChungChi;
                model.NgayHoanThanh = chungChi.NgayHoanThanh;
                model.NgayCap = chungChi.NgayCap;
                model.TrangThai = chungChi.TrangThai;
                model.LyDoThuHoi = chungChi.LyDoThuHoi;
                model.NgayThuHoi = chungChi.NgayThuHoi;
            }
            else
            {
                model.TimThay = false;
            }

            return View(model);
        }
    }
}

