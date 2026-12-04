using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using WebKhoaHoc.Models;
using WebKhoaHoc.Services;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;
using System.Security.Claims;

namespace WebKhoaHoc.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IWebHostEnvironment _hostEnvironment;
        private readonly IGraduationImageComposer _graduationImageComposer;

        public ProfileController(
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IWebHostEnvironment hostEnvironment,
            IGraduationImageComposer graduationImageComposer)
        {
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
            _hostEnvironment = hostEnvironment;
            _graduationImageComposer = graduationImageComposer;
        }

        // 1. Trang Hồ sơ cá nhân (GET)
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            // Đếm số bài học đã hoàn thành
            int soBaiDaHoc = await _context.TienDoHocs
                .CountAsync(t => t.UserId == user.Id && t.DaHoanThanh == true);

            // Tính Cấp độ (Ví dụ: 5 bài = 1 cấp)
            int capDo = (soBaiDaHoc / 5) + 1;
            string tenCapDo = "Tân Binh";

            if (capDo >= 20) tenCapDo = "Huyền Thoại";
            else if (capDo >= 15) tenCapDo = "Cao Thủ";
            else if (capDo >= 10) tenCapDo = "Chuyên Gia";
            else if (capDo >= 5) tenCapDo = "Học Viên Tích Cực";

            ViewBag.SoBaiDaHoc = soBaiDaHoc;
            ViewBag.CapDo = capDo;
            ViewBag.TenCapDo = tenCapDo;

            // Lấy danh sách khóa học đã mua kèm theo danh sách Chương, Bài học để tính %
            var myCourses = await _context.DangKyKhoaHocs
                .Include(d => d.KhoaHoc)
                    .ThenInclude(k => k.ChuongHocs)
                        .ThenInclude(c => c.BaiHocs)
                .Where(d => d.UserId == user.Id)
                .OrderByDescending(d => d.NgayDangKy)
                .ToListAsync();

            ViewBag.MyCourses = myCourses;
            return View(user);
        }

        // 2. Cập nhật thông tin (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(UploadFileValidator.MaxImageSize + 128 * 1024)]
        public async Task<IActionResult> UpdateProfile(
            string hoTen,
            string soDienThoai,
            DateTime? ngaySinh,
            IFormFile? fileAvatar,
            bool dongYCongKhaiTotNghiep)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            ValidatedUpload? avatarUpload = null;
            if (fileAvatar != null)
            {
                avatarUpload = await UploadFileValidator.ValidateImageAsync(fileAvatar);
                if (!avatarUpload.IsValid)
                {
                    TempData["Error"] = avatarUpload.Error;
                    return RedirectToAction("Index");
                }
            }

            user.HoTen = hoTen;
            user.PhoneNumber = soDienThoai;
            user.NgaySinh = ngaySinh;
            user.DongYCongKhaiTotNghiep = dongYCongKhaiTotNghiep;

            // Xử lý Upload Avatar
            if (avatarUpload != null)
            {
                string uploadDir = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "avatars");
                string fileName = await UploadFileValidator.SaveAsync(avatarUpload, uploadDir);
                user.AnhDaiDien = "/uploads/avatars/" + fileName;
            }

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                if (!dongYCongKhaiTotNghiep)
                {
                    var graduationImageUrls = await _context.FacebookPagePosts
                        .Where(post =>
                            post.StudentUserId == user.Id &&
                            post.Type == FacebookPagePostType.StudentGraduated &&
                            (post.Status == FacebookPagePostStatus.PendingPublish ||
                             post.Status == FacebookPagePostStatus.Failed) &&
                            post.AnonymousMessage != null)
                        .Select(post => post.ImageUrl)
                        .ToListAsync();

                    await _context.FacebookPagePosts
                        .Where(post =>
                            post.StudentUserId == user.Id &&
                            post.Type == FacebookPagePostType.StudentGraduated &&
                            (post.Status == FacebookPagePostStatus.PendingPublish ||
                             post.Status == FacebookPagePostStatus.Failed) &&
                            post.AnonymousMessage != null)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(post => post.Message, post => post.AnonymousMessage!)
                            .SetProperty(post => post.ImageUrl, (string?)null)
                            .SetProperty(post => post.StudentUserId, (string?)null)
                            .SetProperty(post => post.AnonymousMessage, (string?)null));

                    foreach (var imageUrl in graduationImageUrls)
                    {
                        await _graduationImageComposer.DeleteAsync(imageUrl);
                    }
                }

                // CẬP NHẬT LẠI COOKIE (CLAIMS) ĐỂ HEADER ĐỔI THEO NGAY LẬP TỨC
                var existingClaims = await _userManager.GetClaimsAsync(user);
                var oldHoTen = existingClaims.FirstOrDefault(c => c.Type == "HoTen");
                var oldAnh = existingClaims.FirstOrDefault(c => c.Type == "AnhDaiDien");
                var oldName = existingClaims.FirstOrDefault(c => c.Type == ClaimTypes.Name);

                // Xóa claim cũ
                if (oldHoTen != null) await _userManager.RemoveClaimAsync(user, oldHoTen);
                if (oldAnh != null) await _userManager.RemoveClaimAsync(user, oldAnh);
                if (oldName != null) await _userManager.RemoveClaimAsync(user, oldName);

                // Thêm claim mới với dữ liệu vừa cập nhật
                await _userManager.AddClaimsAsync(user, new List<Claim>
                {
                    new Claim("HoTen", user.HoTen),
                    new Claim("AnhDaiDien", user.AnhDaiDien ?? ""),
                    new Claim(ClaimTypes.Name, user.HoTen)
                });

                // Đăng xuất và Đăng nhập lại ngầm để làm mới Cookie ngay lập tức
                await _signInManager.SignOutAsync();
                await _signInManager.SignInAsync(user, isPersistent: true);

                TempData["Success"] = "Cập nhật hồ sơ thành công!";
            }
            else
            {
                TempData["Error"] = "Có lỗi xảy ra khi cập nhật.";
            }

            return RedirectToAction("Index");
        }

        // 3. Xem danh sách khóa học của tôi
        public async Task<IActionResult> KhoaHocCuaToi()
        {
            var user = await _userManager.GetUserAsync(User);

            // Include thêm Chương và Bài học để đếm tổng số bài
            var myCourses = _context.DangKyKhoaHocs
                .Include(d => d.KhoaHoc)
                    .ThenInclude(k => k.ChuongHocs)
                        .ThenInclude(c => c.BaiHocs)
                .Where(d => d.UserId == user.Id)
                .ToList();

            // Tính % tiến độ cho từng khóa học
            var tienDos = new Dictionary<int, int>();
            foreach (var item in myCourses)
            {
                int tongSoBai = item.KhoaHoc.ChuongHocs.SelectMany(c => c.BaiHocs).Count();
                int soBaiDaHoc = _context.TienDoHocs.Count(t => t.UserId == user.Id && t.DaHoanThanh == true && t.BaiHoc.ChuongHoc.KhoaHocId == item.KhoaHocId);
                int phanTram = tongSoBai > 0 ? (soBaiDaHoc * 100 / tongSoBai) : 0;
                tienDos[item.KhoaHocId] = phanTram;
            }
            ViewBag.TienDos = tienDos;

            return View(myCourses);
        }

        // 4. Xem lịch sử mua hàng
        public async Task<IActionResult> LichSuDonHang()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            // Lấy danh sách đơn hàng của user, kèm theo chi tiết khóa học và mã giảm giá (nếu có)
            var donHangs = await _context.DonHangs
                .Include(d => d.ChiTiets)
                    .ThenInclude(ct => ct.KhoaHoc)
                        .ThenInclude(k => k.GiangVien) // Include thêm giảng viên để hiển thị
                .Include(d => d.MaGiamGia)
                .Where(d => d.UserId == user.Id)
                .OrderByDescending(d => d.NgayDat)
                .ToListAsync();

            return View(donHangs);
        }

        public async Task<IActionResult> InHoaDon(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var donHang = await _context.DonHangs
                .Include(order => order.MaGiamGia)
                .Include(order => order.ChiTiets)
                    .ThenInclude(item => item.KhoaHoc)
                .FirstOrDefaultAsync(order =>
                    order.Id == id &&
                    order.UserId == user.Id &&
                    order.TrangThai == TrangThaiDonHang.DaThanhToan);

            return donHang == null ? NotFound() : View(donHang);
        }
    }
}