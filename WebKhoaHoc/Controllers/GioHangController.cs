using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using WebKhoaHoc.Services;
using System.IO;
using System.Data;
using Newtonsoft.Json;

namespace WebKhoaHoc.Controllers
{
    [Authorize]
    public class GioHangController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly MoMoService _momoService;
        private readonly PayOSService _payOSService;
        private readonly IConfiguration _config;
        private readonly IWebHostEnvironment _env;
        private readonly MaGiamGiaRedemptionService _maGiamGiaRedemptionService;
        private readonly ThongBaoService _thongBaoService;
        private readonly ILogger<GioHangController> _logger;

        public GioHangController(
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            MoMoService momoService,
            PayOSService payOSService,
            IConfiguration config,
            IWebHostEnvironment env,
            MaGiamGiaRedemptionService maGiamGiaRedemptionService,
            ThongBaoService thongBaoService,
            ILogger<GioHangController> logger)
        {
            _context = context;
            _userManager = userManager;
            _momoService = momoService;
            _payOSService = payOSService;
            _config = config;
            _env = env;
            _maGiamGiaRedemptionService = maGiamGiaRedemptionService;
            _thongBaoService = thongBaoService;
            _logger = logger;
        }

        // 1. Xem Giỏ Hàng
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            var cartItems = _context.GioHangChiTiets
                .Include(g => g.KhoaHoc)
                .Where(g => g.UserId == user.Id)
                .ToList();

            return View(cartItems);
        }

        // 2. Thêm vào giỏ hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Them(int khoaHocId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            var khoaHoc = await _context.KhoaHocs
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.Id == khoaHocId && k.TrangThai);
            if (khoaHoc == null)
            {
                TempData["Error"] = "Khóa học không tồn tại hoặc hiện không được mở bán.";
                return RedirectToAction("Index", "Home");
            }

            if (await _context.DangKyKhoaHocs.AnyAsync(d => d.UserId == user.Id && d.KhoaHocId == khoaHocId))
            {
                TempData["Error"] = "Bạn đã sở hữu khóa học này rồi!";
                return RedirectToAction("Index", "Home");
            }

            var existingItem = _context.GioHangChiTiets
                .FirstOrDefault(g => g.UserId == user.Id && g.KhoaHocId == khoaHocId);

            if (existingItem == null)
            {
                var cartItem = new GioHangChiTiet
                {
                    UserId = user.Id,
                    KhoaHocId = khoaHocId,
                    NgayThem = DateTime.Now
                };
                _context.GioHangChiTiets.Add(cartItem);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã thêm khóa học vào giỏ hàng!";
            }
            else
            {
                TempData["Error"] = "Khóa học này đã có trong giỏ hàng của bạn!";
            }

            return RedirectToAction("Index");
        }

        // 3. Xóa khỏi giỏ hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Xoa(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var item = user == null
                ? null
                : await _context.GioHangChiTiets.FirstOrDefaultAsync(g => g.Id == id && g.UserId == user.Id);
            if (item != null)
            {
                _context.GioHangChiTiets.Remove(item);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã xóa khóa học khỏi giỏ!";
            }
            return RedirectToAction("Index");
        }

        // 4. TRANG THANH TOÁN (GET)
        public async Task<IActionResult> ThanhToan()
        {
            var user = await _userManager.GetUserAsync(User);
            var cartItems = _context.GioHangChiTiets
                .Include(g => g.KhoaHoc)
                .Where(g => g.UserId == user.Id)
                .ToList();

            if (cartItems.Count == 0)
            {
                TempData["Error"] = "Giỏ hàng của bạn đang trống!";
                return RedirectToAction("Index", "Home");
            }

            var cartValidationError = await KiemTraGioHangMuaAsync(user.Id, cartItems);
            if (cartValidationError != null)
            {
                TempData["Error"] = cartValidationError;
                return RedirectToAction("Index");
            }

            ViewBag.TongTien = cartItems.Sum(g => g.KhoaHoc.GiaBan);
            ViewBag.HoTen = user.HoTen;
            ViewBag.Email = user.Email;
            ViewBag.SoDienThoai = user.PhoneNumber;

            return View(cartItems);
        }

        // 4.1. API KIỂM TRA MÃ GIẢM GIÁ
        [HttpPost]
        public async Task<IActionResult> KiemTraMaGiamGia(string maCode)
        {
            if (string.IsNullOrEmpty(maCode))
            {
                return Json(new { success = false, message = "Vui lòng nhập mã!" });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Json(new { success = false, message = "Vui lòng đăng nhập để sử dụng mã giảm giá." });

            var ma = await _context.MaGiamGias
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Ma == maCode.Trim());

            if (ma == null) return Json(new { success = false, message = "Mã không tồn tại!" });
            if (ma.KichHoat != true) return Json(new { success = false, message = "Mã này đã bị vô hiệu hóa!" });
            if (ma.NgayBatDau > DateTime.Now) return Json(new { success = false, message = "Mã này chưa đến thời gian sử dụng!" });
            if (ma.NgayHetHan < DateTime.Now) return Json(new { success = false, message = "Mã này đã hết hạn sử dụng!" });
            if (ma.SoLuong <= 0) return Json(new { success = false, message = "Mã này đã hết lượt sử dụng!" });
            if (await _maGiamGiaRedemptionService.HasUserRedeemedAsync(ma.Id, user.Id))
                return Json(new { success = false, message = "Bạn đã sử dụng mã này rồi." });

            return Json(new { success = true, phanTram = ma.PhanTram, message = $"Áp dụng thành công! Giảm {ma.PhanTram}%" });
        }

        // HÀM PHỤ TRỢ KIỂM TRA THÔNG TIN ĐẦU VÀO
        private bool KiemTraThongTin(string hoTen, string soDienThoai, string email)
        {
            return !string.IsNullOrWhiteSpace(hoTen) &&
                   !string.IsNullOrWhiteSpace(soDienThoai) &&
                   !string.IsNullOrWhiteSpace(email);
        }

        private static decimal TinhTienGiam(decimal tongTienGoc, int phanTram) =>
            decimal.Round(tongTienGoc * phanTram / 100m, 0, MidpointRounding.AwayFromZero);

        private async Task<string?> KiemTraGioHangMuaAsync(string userId, List<GioHangChiTiet> cartItems)
        {
            if (cartItems.Any(item => item.KhoaHoc == null || !item.KhoaHoc.TrangThai))
                return "Giỏ hàng có khóa học không còn được mở bán. Vui lòng xóa khóa học đó khỏi giỏ.";

            var khoaHocIds = cartItems.Select(item => item.KhoaHocId).Distinct().ToList();
            var daSoHuu = await _context.DangKyKhoaHocs
                .AnyAsync(d => d.UserId == userId && khoaHocIds.Contains(d.KhoaHocId));
            if (daSoHuu)
                return "Bạn đã sở hữu một hoặc nhiều khóa học trong giỏ hàng. Vui lòng cập nhật giỏ trước khi thanh toán.";

            return null;
        }

        // 5. XỬ LÝ ĐẶT HÀNG (MOCK) - ĐÃ CHẶN Ở PRODUCTION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XuLyThanhToan(string phuongThuc, string hoTen, string soDienThoai, string email, string maGiamGiaCode)
        {
            if (!_env.IsDevelopment())
            {
                TempData["Error"] = "Chức năng thanh toán mô phỏng đã bị vô hiệu hóa!";
                return RedirectToAction("ThanhToan");
            }

            if (!KiemTraThongTin(hoTen, soDienThoai, email))
            {
                TempData["Error"] = "Vui lòng điền đầy đủ thông tin!";
                return RedirectToAction("ThanhToan");
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");
            var cartItems = _context.GioHangChiTiets.Include(g => g.KhoaHoc).Where(g => g.UserId == user.Id).ToList();
            if (cartItems.Count == 0) return RedirectToAction("Index", "Home");
            var cartValidationError = await KiemTraGioHangMuaAsync(user.Id, cartItems);
            if (cartValidationError != null)
            {
                TempData["Error"] = cartValidationError;
                return RedirectToAction("ThanhToan");
            }

            decimal tongTienGoc = cartItems.Sum(g => g.KhoaHoc.GiaBan);
            decimal soTienGiam = 0;
            int? maGiamGiaId = null;

            if (!string.IsNullOrEmpty(maGiamGiaCode))
            {
                var ma = _context.MaGiamGias.AsNoTracking().FirstOrDefault(m => m.Ma == maGiamGiaCode.Trim() && m.KichHoat && m.NgayBatDau <= DateTime.Now && m.NgayHetHan >= DateTime.Now && m.SoLuong > 0);
                if (ma != null)
                {
                    if (await _maGiamGiaRedemptionService.HasUserRedeemedAsync(ma.Id, user.Id))
                    {
                        TempData["Error"] = "Bạn đã sử dụng mã này rồi!";
                        return RedirectToAction("ThanhToan");
                    }
                    soTienGiam = TinhTienGiam(tongTienGoc, ma.PhanTram);
                    maGiamGiaId = ma.Id;
                }
                else
                {
                    TempData["Error"] = "Mã giảm giá không hợp lệ hoặc đã hết lượt!";
                    return RedirectToAction("ThanhToan");
                }
            }

            decimal thanhTien = tongTienGoc - soTienGiam;

            var donHang = new DonHang
            {
                UserId = user.Id,
                NgayDat = DateTime.Now,
                TongTien = tongTienGoc,
                SoTienGiam = soTienGiam,
                ThanhTien = thanhTien,
                PhuongThucThanhToan = phuongThuc,
                TrangThai = TrangThaiDonHang.DaThanhToan,
                NgayThanhToan = DateTime.Now,
                MaGiamGiaId = maGiamGiaId,
                HoTenNguoiNhan = hoTen,
                SoDienThoaiNguoiNhan = soDienThoai,
                EmailNguoiNhan = email,
                DiaChiXuatHoaDon = null,
                GhiChu = "",
                MaGiaoDich = "MOCK-" + Guid.NewGuid().ToString().Substring(0, 8).ToUpper()
            };

            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
            if (maGiamGiaId.HasValue)
            {
                var redemption = await _maGiamGiaRedemptionService.TryRedeemAsync(
                    maGiamGiaId.Value,
                    user.Id,
                    cancellationToken: HttpContext.RequestAborted);
                if (redemption != MaGiamGiaRedemptionResult.Redeemed)
                {
                    await transaction.RollbackAsync(HttpContext.RequestAborted);
                    TempData["Error"] = redemption == MaGiamGiaRedemptionResult.AlreadyUsedByUser
                        ? "Bạn đã sử dụng mã này rồi!"
                        : "Mã giảm giá vừa hết lượt sử dụng. Vui lòng thử lại.";
                    return RedirectToAction("ThanhToan");
                }
            }

            _context.DonHangs.Add(donHang);
            await _context.SaveChangesAsync();

            foreach (var item in cartItems)
            {
                _context.ChiTietDonHangs.Add(new ChiTietDonHang { DonHangId = donHang.Id, KhoaHocId = item.KhoaHocId, DonGia = item.KhoaHoc.GiaBan });
                _context.DangKyKhoaHocs.Add(new DangKyKhoaHoc { UserId = user.Id, KhoaHocId = item.KhoaHocId, DonHangId = donHang.Id, NgayDangKy = DateTime.Now });
            }

            await _thongBaoService.AddIfMissingAsync(
                user.Id,
                LoaiThongBao.ThanhToanThanhCong,
                "Thanh toán thành công",
                $"Đơn hàng #{donHang.Id} đã thanh toán thành công. Bạn có thể bắt đầu học ngay.",
                "/Profile/LichSuDonHang",
                $"payment-order:{donHang.Id}",
                donHang.Id,
                HttpContext.RequestAborted);
            _context.GioHangChiTiets.RemoveRange(cartItems);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync(HttpContext.RequestAborted);

            TempData["Success"] = "Thanh toán thành công! Bạn đã sở hữu khóa học.";
            return RedirectToAction("KhoaHocCuaToi", "Profile");
        }

        // 6. ĐĂNG KÝ KHÓA HỌC MIỄN PHÍ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangKyMienPhi(int khoaHocId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            var khoaHoc = await _context.KhoaHocs.FindAsync(khoaHocId);
            if (khoaHoc == null || !khoaHoc.TrangThai)
            {
                TempData["Error"] = "Khóa học không tồn tại hoặc hiện không được mở bán.";
                return RedirectToAction("Index", "Home");
            }

            if (!khoaHoc.LaMienPhi && khoaHoc.GiaBan > 0)
            {
                TempData["Error"] = "Khóa học này không phải khóa học miễn phí.";
                return RedirectToAction("ChiTiet", "KhoaHoc", new { id = khoaHocId });
            }

            var daMua = _context.DangKyKhoaHocs.Any(d => d.UserId == user.Id && d.KhoaHocId == khoaHocId);
            if (daMua)
            {
                TempData["Error"] = "Bạn đã sở hữu khóa học này rồi!";
                return RedirectToAction("ChiTiet", "KhoaHoc", new { id = khoaHocId });
            }

            var donHang = new DonHang
            {
                UserId = user.Id,
                NgayDat = DateTime.Now,
                TongTien = 0,
                ThanhTien = 0,
                TrangThai = TrangThaiDonHang.DaThanhToan,
                PhuongThucThanhToan = "Miễn phí",
                NgayThanhToan = DateTime.Now,
                HoTenNguoiNhan = user.HoTen,
                EmailNguoiNhan = user.Email,
                SoDienThoaiNguoiNhan = user.PhoneNumber,
                MaGiaoDich = "FREE-" + Guid.NewGuid().ToString().Substring(0, 6).ToUpper(),
                GhiChu = "",
                DiaChiXuatHoaDon = null
            };
            _context.DonHangs.Add(donHang);
            await _context.SaveChangesAsync();

            _context.ChiTietDonHangs.Add(new ChiTietDonHang { DonHangId = donHang.Id, KhoaHocId = khoaHocId, DonGia = 0 });
            _context.DangKyKhoaHocs.Add(new DangKyKhoaHoc { UserId = user.Id, KhoaHocId = khoaHocId, DonHangId = donHang.Id, NgayDangKy = DateTime.Now });
            await _thongBaoService.AddIfMissingAsync(
                user.Id,
                LoaiThongBao.DangKyKhoaHoc,
                "Đăng ký khóa học thành công",
                $"Bạn đã đăng ký khóa học \"{khoaHoc.TenKhoaHoc}\" miễn phí.",
                $"/HocTap/Index/{khoaHocId}",
                $"free-enrollment:{khoaHocId}",
                khoaHocId,
                HttpContext.RequestAborted);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Đăng ký khóa học miễn phí thành công! Bắt đầu học thôi.";
            return RedirectToAction("Index", "HocTap", new { id = khoaHocId });
        }

        // =========================================================
        // PHẦN THANH TOÁN CHUYỂN KHOẢN (VIETQR)
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThanhToanChuyenKhoan(string hoTen, string soDienThoai, string email, string maGiamGiaCode)
        {
            if (!KiemTraThongTin(hoTen, soDienThoai, email))
            {
                TempData["Error"] = "Vui lòng điền đầy đủ thông tin!";
                return RedirectToAction("ThanhToan");
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");
            var cartItems = _context.GioHangChiTiets.Include(g => g.KhoaHoc).Where(g => g.UserId == user.Id).ToList();
            if (cartItems.Count == 0) return RedirectToAction("Index", "Home");
            var cartValidationError = await KiemTraGioHangMuaAsync(user.Id, cartItems);
            if (cartValidationError != null)
            {
                TempData["Error"] = cartValidationError;
                return RedirectToAction("ThanhToan");
            }

            decimal tongTienGoc = cartItems.Sum(g => g.KhoaHoc.GiaBan);
            decimal soTienGiam = 0;
            int? maGiamGiaId = null;

            if (!string.IsNullOrEmpty(maGiamGiaCode))
            {
                var ma = _context.MaGiamGias.AsNoTracking().FirstOrDefault(m => m.Ma == maGiamGiaCode.Trim() && m.KichHoat && m.NgayBatDau <= DateTime.Now && m.NgayHetHan >= DateTime.Now && m.SoLuong > 0);
                if (ma != null)
                {
                    if (await _maGiamGiaRedemptionService.HasUserRedeemedAsync(ma.Id, user.Id))
                    {
                        TempData["Error"] = "Bạn đã sử dụng mã này rồi!";
                        return RedirectToAction("ThanhToan");
                    }
                    soTienGiam = TinhTienGiam(tongTienGoc, ma.PhanTram);
                    maGiamGiaId = ma.Id;
                }
                else
                {
                    TempData["Error"] = "Mã giảm giá không hợp lệ hoặc đã hết lượt!";
                    return RedirectToAction("ThanhToan");
                }
            }
            decimal thanhTien = tongTienGoc - soTienGiam;

            var donHang = new DonHang
            {
                UserId = user.Id,
                NgayDat = DateTime.Now,
                TongTien = tongTienGoc,
                SoTienGiam = soTienGiam,
                ThanhTien = thanhTien,
                PhuongThucThanhToan = "Chuyển khoản (VietQR)",
                TrangThai = TrangThaiDonHang.ChoThanhToan,
                MaGiamGiaId = maGiamGiaId,
                HoTenNguoiNhan = hoTen,
                SoDienThoaiNguoiNhan = soDienThoai,
                EmailNguoiNhan = email,
                DiaChiXuatHoaDon = null,
                GhiChu = "",
                MaGiaoDich = "CK-" + Guid.NewGuid().ToString().Substring(0, 8).ToUpper()
            };
            _context.DonHangs.Add(donHang);
            await _context.SaveChangesAsync();

            foreach (var item in cartItems)
            {
                _context.ChiTietDonHangs.Add(new ChiTietDonHang { DonHangId = donHang.Id, KhoaHocId = item.KhoaHocId, DonGia = item.KhoaHoc.GiaBan });
            }

            // XÓA GIỎ HÀNG KHI TẠO ĐƠN VIETQR THÀNH CÔNG
            _context.GioHangChiTiets.RemoveRange(cartItems);
            await _context.SaveChangesAsync();

            string addInfo = "EDUTECH " + donHang.Id;
            string bankId = "MB";
            string accountNo = "0362923085";
            string accountName = "LY TIEU BAO";
            string qrUrl = $"https://img.vietqr.io/image/{bankId}-{accountNo}-compact2.png?amount={thanhTien}&addInfo={Uri.EscapeDataString(addInfo)}&accountName={Uri.EscapeDataString(accountName)}";

            ViewBag.DonHangId = donHang.Id;
            ViewBag.SoTien = thanhTien;
            ViewBag.NoiDung = addInfo;
            ViewBag.QrUrl = qrUrl;
            ViewBag.TenNganHang = "MB Bank";
            ViewBag.SoTaiKhoan = accountNo;
            ViewBag.ChuTaiKhoan = accountName;

            return View("ThanhToanChuyenKhoan");
        }

        // =========================================================
        // PHẦN THANH TOÁN MOMO
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThanhToanMoMo(string hoTen, string soDienThoai, string email, string maGiamGiaCode)
        {
            if (!KiemTraThongTin(hoTen, soDienThoai, email))
            {
                TempData["Error"] = "Vui lòng điền đầy đủ thông tin!";
                return RedirectToAction("ThanhToan");
            }

            return await XuLyThanhToanMoMoAsync(hoTen, soDienThoai, email, maGiamGiaCode);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThanhToanPayOS(
            string hoTen,
            string soDienThoai,
            string email,
            string maGiamGiaCode)
        {
            if (!KiemTraThongTin(hoTen, soDienThoai, email))
            {
                TempData["Error"] = "Vui lòng điền đầy đủ thông tin!";
                return RedirectToAction("ThanhToan");
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Index", "Home");

            var cartItems = await _context.GioHangChiTiets
                .Include(item => item.KhoaHoc)
                .Where(item => item.UserId == user.Id)
                .ToListAsync();
            if (cartItems.Count == 0)
                return RedirectToAction("Index", "Home");

            var cartValidationError = await KiemTraGioHangMuaAsync(user.Id, cartItems);
            if (cartValidationError != null)
            {
                TempData["Error"] = cartValidationError;
                return RedirectToAction("ThanhToan");
            }

            var tongTienGoc = cartItems.Sum(item => item.KhoaHoc.GiaBan);
            decimal soTienGiam = 0;
            int? maGiamGiaId = null;
            if (!string.IsNullOrWhiteSpace(maGiamGiaCode))
            {
                var ma = await _context.MaGiamGias
                    .AsNoTracking()
                    .FirstOrDefaultAsync(item =>
                        item.Ma == maGiamGiaCode.Trim() &&
                        item.KichHoat &&
                        item.NgayBatDau <= DateTime.Now &&
                        item.NgayHetHan >= DateTime.Now &&
                        item.SoLuong > 0);

                if (ma == null)
                {
                    TempData["Error"] = "Mã giảm giá không hợp lệ hoặc đã hết lượt!";
                    return RedirectToAction("ThanhToan");
                }

                if (await _maGiamGiaRedemptionService.HasUserRedeemedAsync(ma.Id, user.Id))
                {
                    TempData["Error"] = "Bạn đã sử dụng mã này rồi!";
                    return RedirectToAction("ThanhToan");
                }

                soTienGiam = TinhTienGiam(tongTienGoc, ma.PhanTram);
                maGiamGiaId = ma.Id;
            }

            var thanhTien = tongTienGoc - soTienGiam;
            if (thanhTien <= 0 ||
                decimal.Truncate(thanhTien) != thanhTien ||
                thanhTien > int.MaxValue)
            {
                TempData["Error"] = "Số tiền thanh toán không hợp lệ. Vui lòng kiểm tra lại giỏ hàng.";
                return RedirectToAction("ThanhToan");
            }

            try
            {
                _payOSService.ValidateConfiguration();
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Cấu hình PayOS chưa hợp lệ.");
                TempData["Error"] = "PayOS chưa được cấu hình đầy đủ. Vui lòng liên hệ quản trị viên.";
                return RedirectToAction("ThanhToan");
            }

            var donHang = new DonHang
            {
                UserId = user.Id,
                NgayDat = DateTime.Now,
                TongTien = tongTienGoc,
                SoTienGiam = soTienGiam,
                ThanhTien = thanhTien,
                PhuongThucThanhToan = "VietQR (PayOS)",
                TrangThai = TrangThaiDonHang.ChoThanhToan,
                MaGiamGiaId = maGiamGiaId,
                HoTenNguoiNhan = hoTen,
                SoDienThoaiNguoiNhan = soDienThoai,
                EmailNguoiNhan = email,
                GhiChu = string.Empty,
                MaGiaoDich = "PAYOS-PENDING"
            };

            await using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                _context.DonHangs.Add(donHang);
                await _context.SaveChangesAsync();

                var orderCode = (long)donHang.Id;
                donHang.MaGiaoDich = $"PAYOS-{orderCode}";
                foreach (var item in cartItems)
                {
                    _context.ChiTietDonHangs.Add(new ChiTietDonHang
                    {
                        DonHangId = donHang.Id,
                        KhoaHocId = item.KhoaHocId,
                        DonGia = item.KhoaHoc.GiaBan
                    });
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }

            try
            {
                var returnBaseUrl = GetPayOSReturnBaseUrl();
                var returnUrl = $"{returnBaseUrl}/GioHang/PayOSReturn?donHangId={donHang.Id}";
                var cancelUrl = $"{returnBaseUrl}/GioHang/PayOSReturn?donHangId={donHang.Id}&cancel=true";
                var checkoutUrl = await _payOSService.CreatePaymentLinkAsync(
                    donHang.Id,
                    checked((int)thanhTien),
                    $"SPACEX-VN DH {donHang.Id}",
                    returnUrl,
                    cancelUrl,
                    HttpContext.RequestAborted);

                return Redirect(checkoutUrl);
            }
            catch (PayOS.Exceptions.PayOSException ex)
            {
                _logger.LogError(ex, "Không tạo được link PayOS cho đơn hàng {OrderId}.", donHang.Id);
                TempData["Error"] = "Không tạo được link thanh toán PayOS. Đơn hàng vẫn đang chờ thanh toán; vui lòng thử lại.";
                return RedirectToAction("ThanhToan");
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Cấu hình PayOS chưa hợp lệ cho đơn hàng {OrderId}.", donHang.Id);
                TempData["Error"] = "PayOS chưa được cấu hình đầy đủ. Vui lòng liên hệ quản trị viên.";
                return RedirectToAction("ThanhToan");
            }
        }

        private async Task<IActionResult> XuLyThanhToanMoMoAsync(
            string hoTen,
            string soDienThoai,
            string email,
            string maGiamGiaCode)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");
            var cartItems = _context.GioHangChiTiets.Include(g => g.KhoaHoc).Where(g => g.UserId == user.Id).ToList();
            if (cartItems.Count == 0) return RedirectToAction("Index", "Home");
            var cartValidationError = await KiemTraGioHangMuaAsync(user.Id, cartItems);
            if (cartValidationError != null)
            {
                TempData["Error"] = cartValidationError;
                return RedirectToAction("ThanhToan");
            }

            decimal tongTienGoc = cartItems.Sum(g => g.KhoaHoc.GiaBan);
            decimal soTienGiam = 0;
            int? maGiamGiaId = null;

            if (!string.IsNullOrEmpty(maGiamGiaCode))
            {
                var ma = _context.MaGiamGias.AsNoTracking().FirstOrDefault(m => m.Ma == maGiamGiaCode.Trim() && m.KichHoat && m.NgayBatDau <= DateTime.Now && m.NgayHetHan >= DateTime.Now && m.SoLuong > 0);
                if (ma != null)
                {
                    if (await _maGiamGiaRedemptionService.HasUserRedeemedAsync(ma.Id, user.Id))
                    {
                        TempData["Error"] = "Bạn đã sử dụng mã này rồi!";
                        return RedirectToAction("ThanhToan");
                    }
                    soTienGiam = TinhTienGiam(tongTienGoc, ma.PhanTram);
                    maGiamGiaId = ma.Id;
                }
                else
                {
                    TempData["Error"] = "Mã giảm giá không hợp lệ hoặc đã hết lượt!";
                    return RedirectToAction("ThanhToan");
                }
            }
            decimal thanhTien = tongTienGoc - soTienGiam;

            var donHang = new DonHang
            {
                UserId = user.Id,
                NgayDat = DateTime.Now,
                TongTien = tongTienGoc,
                SoTienGiam = soTienGiam,
                ThanhTien = thanhTien,
                PhuongThucThanhToan = "Ví MoMo",
                TrangThai = TrangThaiDonHang.ChoThanhToan,
                MaGiamGiaId = maGiamGiaId,
                HoTenNguoiNhan = hoTen,
                SoDienThoaiNguoiNhan = soDienThoai,
                EmailNguoiNhan = email,
                DiaChiXuatHoaDon = null,
                GhiChu = "",
                MaGiaoDich = "MOMO-" + Guid.NewGuid().ToString().Substring(0, 8).ToUpper()
            };
            _context.DonHangs.Add(donHang);
            await _context.SaveChangesAsync();

            foreach (var item in cartItems)
            {
                _context.ChiTietDonHangs.Add(new ChiTietDonHang { DonHangId = donHang.Id, KhoaHocId = item.KhoaHocId, DonGia = item.KhoaHoc.GiaBan });
            }
            // KHÔNG XÓA GIỎ HÀNG Ở ĐÂY, VÌ NẾU KHÁCH HỦY THÌ CÒN GIỎ
            await _context.SaveChangesAsync();

            string orderId = $"{donHang.Id}_{DateTime.Now.Ticks}";
            string orderInfo = $"Thanh toan don hang #{donHang.Id} - EduTech";
            long amount = (long)thanhTien;

            try
            {
                var domain = GetMoMoBaseUrl();
                var returnUrl = $"{domain}/GioHang/MoMoReturn";
                var notifyUrl = $"{domain}/GioHang/MoMoIPN";
                var payUrl = await _momoService.CreatePaymentUrl(orderId, orderInfo, amount, returnUrl, notifyUrl);

                if (payUrl != null)
                {
                    return Redirect(payUrl);
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi MoMo: " + ex.Message;
                return RedirectToAction("ThanhToan");
            }

            TempData["Error"] = "Không lấy được link thanh toán MoMo.";
            return RedirectToAction("ThanhToan");
        }

        // 8. MOMO CHUYỂN HƯỚNG VỀ (RETURN URL)
        [AllowAnonymous]
        public async Task<IActionResult> MoMoReturn(string orderId, int resultCode)
        {
            if (resultCode == 0)
            {
                TempData["Success"] = "MoMo đã tiếp nhận kết quả. Đơn hàng sẽ được kích hoạt sau khi hệ thống xác thực giao dịch.";
            }
            else
            {
                TempData["Error"] = "Thanh toán MoMo chưa hoàn tất. Bạn có thể thử lại trong lịch sử đơn hàng.";
            }

            return RedirectToAction("LichSuDonHang", "Profile");
        }

        // 9. MOMO GỌI NGẦM VÀO SERVER BÁO KẾT QUẢ (IPN URL)
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> MoMoIPN()
        {
            using (var reader = new StreamReader(Request.Body))
            {
                var body = await reader.ReadToEndAsync();
                var data = JsonConvert.DeserializeObject<dynamic>(body);

                string rawData = $"accessKey={_config["MoMo:AccessKey"]}&amount={data.amount}&extraData={data.extraData}&message={data.message}&orderId={data.orderId}&orderInfo={data.orderInfo}&orderType={data.orderType}&partnerCode={data.partnerCode}&payType={data.payType}&requestId={data.requestId}&responseTime={data.responseTime}&resultCode={data.resultCode}&transId={data.transId}";
                string signature = data.signature;

                if (!_momoService.VerifySignature(signature, rawData))
                {
                    return BadRequest("Chữ ký không hợp lệ!");
                }

                if (data.resultCode == 0)
                {
                    string orderIdStr = data.orderId.ToString();
                    string[] parts = orderIdStr.Split('_');

                    if (parts.Length > 0 && int.TryParse(parts[0], out int donHangId))
                    {
                        var donHang = await _context.DonHangs
                            .AsNoTracking()
                            .FirstOrDefaultAsync(order => order.Id == donHangId);

                        if (donHang != null && donHang.TrangThai == TrangThaiDonHang.ChoThanhToan)
                        {
                            long amountPaid = (long)data.amount;
                            if (amountPaid != (long)donHang.ThanhTien)
                            {
                                return BadRequest("Số tiền thanh toán không khớp!");
                            }

                            string transId = (string)data.transId.ToString();
                            string? redemptionConflict = null;
                            await using (var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted))
                            {
                                var ngayThanhToan = DateTime.Now;
                                var claimed = await _context.DonHangs
                                    .Where(order =>
                                        order.Id == donHang.Id &&
                                        order.TrangThai == TrangThaiDonHang.ChoThanhToan)
                                    .ExecuteUpdateAsync(setters => setters
                                        .SetProperty(order => order.TrangThai, TrangThaiDonHang.DaThanhToan)
                                        .SetProperty(order => order.NgayThanhToan, ngayThanhToan)
                                        .SetProperty(order => order.MaGiaoDich, transId)
                                        .SetProperty(order => order.GhiChu, string.Empty));
                                if (claimed == 0)
                                {
                                    await RecordLatePaymentForReconciliationAsync(
                                        donHang.Id,
                                        "MOMO-LATE-PAID:",
                                        "MoMo",
                                        HttpContext.RequestAborted);
                                    await transaction.CommitAsync(HttpContext.RequestAborted);
                                    return NoContent();
                                }

                                if (donHang.MaGiamGiaId.HasValue)
                                {
                                    var redemption = await _maGiamGiaRedemptionService.TryRedeemAsync(
                                        donHang.MaGiamGiaId.Value,
                                        donHang.UserId,
                                        donHang.Id,
                                        HttpContext.RequestAborted);
                                    if (redemption != MaGiamGiaRedemptionResult.Redeemed)
                                    {
                                        redemptionConflict = redemption == MaGiamGiaRedemptionResult.AlreadyUsedByUser
                                            ? "tài khoản đã sử dụng mã này cho đơn hàng khác"
                                            : "mã giảm giá đã hết lượt";
                                        await transaction.RollbackAsync(HttpContext.RequestAborted);
                                    }
                                }

                                if (redemptionConflict == null)
                                {
                                    var chiTiets = await _context.ChiTietDonHangs
                                        .AsNoTracking()
                                        .Where(item => item.DonHangId == donHang.Id)
                                        .ToListAsync(HttpContext.RequestAborted);
                                    foreach (var item in chiTiets)
                                    {
                                        var daDangKy = await _context.DangKyKhoaHocs.AnyAsync(
                                            registration => registration.UserId == donHang.UserId &&
                                                registration.KhoaHocId == item.KhoaHocId,
                                            HttpContext.RequestAborted);
                                        if (!daDangKy)
                                        {
                                            _context.DangKyKhoaHocs.Add(new DangKyKhoaHoc
                                            {
                                                UserId = donHang.UserId,
                                                KhoaHocId = item.KhoaHocId,
                                                DonHangId = donHang.Id,
                                                NgayDangKy = ngayThanhToan
                                            });
                                        }
                                    }

                                    var khoaHocIdsTrongDon = chiTiets.Select(item => item.KhoaHocId).ToList();
                                    var cartItems = await _context.GioHangChiTiets
                                        .Where(item =>
                                            item.UserId == donHang.UserId &&
                                            khoaHocIdsTrongDon.Contains(item.KhoaHocId))
                                        .ToListAsync(HttpContext.RequestAborted);
                                    if (cartItems.Count > 0)
                                        _context.GioHangChiTiets.RemoveRange(cartItems);

                                    await _thongBaoService.AddIfMissingAsync(
                                        donHang.UserId,
                                        LoaiThongBao.ThanhToanThanhCong,
                                        "Thanh toán thành công",
                                        $"Đơn hàng #{donHang.Id} đã thanh toán thành công. Bạn có thể bắt đầu học ngay.",
                                        "/Profile/LichSuDonHang",
                                        $"payment-order:{donHang.Id}",
                                        donHang.Id,
                                        HttpContext.RequestAborted);
                                    await _context.SaveChangesAsync(HttpContext.RequestAborted);
                                    await transaction.CommitAsync(HttpContext.RequestAborted);
                                    return NoContent();
                                }
                            }

                            var ghiChu = $"MoMo đã nhận tiền nhưng {redemptionConflict}; cần admin xử lý thủ công.";
                            await _context.DonHangs
                                .Where(order =>
                                    order.Id == donHang.Id &&
                                    order.TrangThai == TrangThaiDonHang.ChoThanhToan)
                                .ExecuteUpdateAsync(setters => setters
                                    .SetProperty(order => order.MaGiaoDich, transId)
                                    .SetProperty(order => order.GhiChu, ghiChu));
                            _logger.LogError(
                                "MoMo payment {TransactionId} for order {OrderId} received, but voucher redemption failed: {Reason}",
                                transId,
                                donHang.Id,
                                redemptionConflict);
                        }
                        else if (donHang?.TrangThai == TrangThaiDonHang.DaHuy)
                        {
                            long amountPaid = (long)data.amount;
                            if (amountPaid != (long)donHang.ThanhTien)
                                return BadRequest("Số tiền thanh toán không khớp!");

                            await RecordLatePaymentForReconciliationAsync(
                                donHang.Id,
                                "MOMO-LATE-PAID:",
                                "MoMo",
                                HttpContext.RequestAborted);
                        }
                    }
                }
                return NoContent();
            }
        }

        [AllowAnonymous]
        public IActionResult PayOSReturn(bool cancel = false)
        {
            TempData[cancel ? "Error" : "Success"] = cancel
                ? "Bạn đã hủy thanh toán. Đơn hàng vẫn đang chờ thanh toán."
                : "PayOS đã chuyển bạn về website. Trạng thái đơn sẽ được cập nhật sau khi hệ thống xác thực giao dịch.";
            return RedirectToAction("LichSuDonHang", "Profile");
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult PayOSWebhookSetup()
        {
            var webhookUrl = $"{GetPayOSBaseUrl()}/GioHang/PayOSWebhook";
            return View("PayOSWebhookSetup", webhookUrl);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayOSWebhookSetup(CancellationToken cancellationToken)
        {
            string webhookUrl;
            try
            {
                webhookUrl = $"{GetPayOSBaseUrl()}/GioHang/PayOSWebhook";
                _payOSService.ValidateConfiguration();
                await _payOSService.ConfirmWebhookAsync(webhookUrl, cancellationToken);
            }
            catch (PayOS.Exceptions.PayOSException ex)
            {
                _logger.LogError(ex, "Không xác nhận được webhook PayOS.");
                TempData["Error"] = "PayOS không xác nhận được webhook. Kiểm tra URL công khai và thử lại.";
                return View("PayOSWebhookSetup", _config["PayOS:BaseUrl"]?.TrimEnd('/') + "/GioHang/PayOSWebhook");
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Cấu hình webhook PayOS chưa hợp lệ.");
                TempData["Error"] = "Cấu hình PayOS chưa hợp lệ. Kiểm tra User Secrets và URL HTTPS công khai.";
                return View("PayOSWebhookSetup", _config["PayOS:BaseUrl"]?.TrimEnd('/') + "/GioHang/PayOSWebhook");
            }

            TempData["Success"] = "Webhook PayOS đã được xác nhận.";
            return View("PayOSWebhookSetup", webhookUrl);
        }

        [AllowAnonymous]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> PayOSWebhook()
        {
            using var reader = new StreamReader(Request.Body);
            var rawBody = await reader.ReadToEndAsync(HttpContext.RequestAborted);

            PayOS.Models.Webhooks.WebhookData webhookData;
            try
            {
                webhookData = await _payOSService.VerifyWebhookAsync(rawBody);
            }
            catch (PayOS.Exceptions.WebhookException ex)
            {
                _logger.LogWarning(ex, "PayOS gửi webhook có chữ ký hoặc nội dung không hợp lệ.");
                return BadRequest();
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Thiếu cấu hình để xác minh webhook PayOS.");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }

            if (!string.Equals(webhookData.Code, "00", StringComparison.Ordinal))
                return Ok();

            var donHang = await _context.DonHangs
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    order => order.MaGiaoDich == $"PAYOS-{webhookData.OrderCode}",
                    HttpContext.RequestAborted);
            if (donHang == null)
            {
                _logger.LogWarning("PayOS webhook tham chiếu mã đơn không tồn tại: {OrderCode}.", webhookData.OrderCode);
                return Ok();
            }

            if ((decimal)webhookData.Amount != donHang.ThanhTien)
            {
                _logger.LogWarning(
                    "PayOS webhook sai số tiền cho đơn {OrderId}. Nhận {Amount}, cần {ExpectedAmount}.",
                    donHang.Id,
                    webhookData.Amount,
                    donHang.ThanhTien);
                return BadRequest();
            }

            if (donHang.TrangThai == TrangThaiDonHang.DaHuy)
            {
                await RecordLatePaymentForReconciliationAsync(
                    donHang.Id,
                    "PAYOS-LATE-PAID:",
                    "PayOS",
                    HttpContext.RequestAborted);

                return Ok();
            }

            if (donHang.TrangThai != TrangThaiDonHang.ChoThanhToan)
                return Ok();

            string? redemptionConflict = null;
            await using (var transaction = await _context.Database.BeginTransactionAsync(HttpContext.RequestAborted))
            {
                var ngayThanhToan = DateTime.Now;
                var claimed = await _context.DonHangs
                    .Where(order =>
                        order.Id == donHang.Id &&
                        order.TrangThai == TrangThaiDonHang.ChoThanhToan)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(order => order.TrangThai, TrangThaiDonHang.DaThanhToan)
                        .SetProperty(order => order.NgayThanhToan, ngayThanhToan)
                        .SetProperty(order => order.GhiChu, string.Empty),
                        HttpContext.RequestAborted);

                if (claimed == 0)
                {
                    await RecordLatePaymentForReconciliationAsync(
                        donHang.Id,
                        "PAYOS-LATE-PAID:",
                        "PayOS",
                        HttpContext.RequestAborted);
                    await transaction.CommitAsync(HttpContext.RequestAborted);
                    return Ok();
                }

                if (donHang.MaGiamGiaId.HasValue)
                {
                    var redemption = await _maGiamGiaRedemptionService.TryRedeemAsync(
                        donHang.MaGiamGiaId.Value,
                        donHang.UserId,
                        donHang.Id,
                        HttpContext.RequestAborted);
                    if (redemption != MaGiamGiaRedemptionResult.Redeemed)
                    {
                        redemptionConflict = redemption == MaGiamGiaRedemptionResult.AlreadyUsedByUser
                            ? "tài khoản đã sử dụng mã này cho đơn hàng khác"
                            : "mã giảm giá đã hết lượt";
                        await transaction.RollbackAsync(HttpContext.RequestAborted);
                    }
                }

                if (redemptionConflict == null)
                {
                    var chiTiets = await _context.ChiTietDonHangs
                        .AsNoTracking()
                        .Where(item => item.DonHangId == donHang.Id)
                        .ToListAsync(HttpContext.RequestAborted);
                    foreach (var item in chiTiets)
                    {
                        var daDangKy = await _context.DangKyKhoaHocs.AnyAsync(
                            registration =>
                                registration.UserId == donHang.UserId &&
                                registration.KhoaHocId == item.KhoaHocId,
                            HttpContext.RequestAborted);
                        if (!daDangKy)
                        {
                            _context.DangKyKhoaHocs.Add(new DangKyKhoaHoc
                            {
                                UserId = donHang.UserId,
                                KhoaHocId = item.KhoaHocId,
                                DonHangId = donHang.Id,
                                NgayDangKy = ngayThanhToan
                            });
                        }
                    }

                    var khoaHocIds = chiTiets.Select(item => item.KhoaHocId).ToList();
                    var cartItems = await _context.GioHangChiTiets
                        .Where(item =>
                            item.UserId == donHang.UserId &&
                            khoaHocIds.Contains(item.KhoaHocId))
                        .ToListAsync(HttpContext.RequestAborted);
                    if (cartItems.Count > 0)
                        _context.GioHangChiTiets.RemoveRange(cartItems);

                    await _thongBaoService.AddIfMissingAsync(
                        donHang.UserId,
                        LoaiThongBao.ThanhToanThanhCong,
                        "Thanh toán thành công",
                        $"Đơn hàng #{donHang.Id} đã thanh toán thành công. Bạn có thể bắt đầu học ngay.",
                        "/Profile/LichSuDonHang",
                        $"payment-order:{donHang.Id}",
                        donHang.Id,
                        HttpContext.RequestAborted);
                    await _context.SaveChangesAsync(HttpContext.RequestAborted);
                    await transaction.CommitAsync(HttpContext.RequestAborted);
                    return Ok();
                }
            }

            var ghiChu = $"PayOS đã nhận tiền nhưng {redemptionConflict}; cần admin xử lý thủ công.";
            await _context.DonHangs
                .Where(order =>
                    order.Id == donHang.Id &&
                    order.TrangThai == TrangThaiDonHang.ChoThanhToan)
                .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.GhiChu, ghiChu),
                    HttpContext.RequestAborted);
            _logger.LogError(
                "PayOS payment {TransactionId} for order {OrderId} received, but voucher redemption failed: {Reason}",
                webhookData.Reference,
                donHang.Id,
                redemptionConflict);
            return Ok();
        }

        // =========================================================
        // TÍNH NĂNG THANH TOÁN LẠI (TỪ LỊCH SỬ ĐƠN HÀNG)
        // =========================================================

        // 11. THANH TOÁN LẠI ĐƠN HÀNG MOMO
        public async Task<IActionResult> ThanhToanLaiMoMo(int donHangId)
        {
            var donHang = await _context.DonHangs.FindAsync(donHangId);
            var user = await _userManager.GetUserAsync(User);
            if (donHang == null || user == null || donHang.UserId != user.Id || donHang.TrangThai != TrangThaiDonHang.ChoThanhToan)
            {
                TempData["Error"] = "Đơn hàng không hợp lệ hoặc đã được xử lý!";
                return RedirectToAction("LichSuDonHang", "Profile");
            }

            // Không tạo link MoMo mới cho đơn đã quá hạn.
            if (donHang.NgayDat.AddHours(1) < DateTime.Now)
            {
                TempData["Error"] = "Đơn hàng đã quá hạn thanh toán. Vui lòng đặt lại đơn mới!";
                return RedirectToAction("LichSuDonHang", "Profile");
            }

            string orderId = $"{donHang.Id}_{DateTime.Now.Ticks}";
            string orderInfo = $"Thanh toan lai don hang #{donHang.Id} - EduTech";
            long amount = (long)donHang.ThanhTien;

            try
            {
                var domain = GetMoMoBaseUrl();
                var returnUrl = $"{domain}/GioHang/MoMoReturn";
                var notifyUrl = $"{domain}/GioHang/MoMoIPN";
                var payUrl = await _momoService.CreatePaymentUrl(orderId, orderInfo, amount, returnUrl, notifyUrl);
                if (payUrl != null)
                {
                    return Redirect(payUrl);
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi MoMo: " + ex.Message;
            }

            return RedirectToAction("LichSuDonHang", "Profile");
        }

        private async Task RecordLatePaymentForReconciliationAsync(
            int orderId,
            string marker,
            string provider,
            CancellationToken cancellationToken)
        {
            var note = $"{marker} {provider} báo đã nhận tiền cho đơn đã hủy. Cần admin đối soát.";
            var updated = await _context.DonHangs
                .Where(order =>
                    order.Id == orderId &&
                    order.TrangThai == TrangThaiDonHang.DaHuy &&
                    !order.GhiChu.StartsWith(marker))
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(order => order.GhiChu, note),
                    cancellationToken);

            if (updated > 0)
            {
                _logger.LogError(
                    "{Provider} báo đã nhận tiền cho đơn đã hủy {OrderId}; cần admin đối soát.",
                    provider,
                    orderId);
            }
        }

        private string GetMoMoBaseUrl()
        {
            var configuredUrl = _config["MoMo:BaseUrl"];
            if (!Uri.TryCreate(configuredUrl, UriKind.Absolute, out var uri) ||
                !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Cần cấu hình MoMo:BaseUrl bằng URL HTTPS công khai hiện tại trong User Secrets hoặc biến môi trường.");
            }

            return uri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
        }

        private string GetPayOSBaseUrl()
        {
            var configuredUrl = _config["PayOS:BaseUrl"];
            if (!Uri.TryCreate(configuredUrl, UriKind.Absolute, out var uri) ||
                !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Cần cấu hình PayOS:BaseUrl bằng URL HTTPS công khai trong User Secrets hoặc biến môi trường.");
            }

            return uri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
        }

        private string GetPayOSReturnBaseUrl()
        {
            if (!_env.IsDevelopment())
                return GetPayOSBaseUrl();

            var requestUrl = $"{Request.Scheme}://{Request.Host}";
            if (!Uri.TryCreate(requestUrl, UriKind.Absolute, out var uri) ||
                !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "URL quay về PayOS cần dùng HTTPS. Hãy mở website bằng URL HTTPS.");
            }

            return uri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
        }

        // 12. THANH TOÁN LẠI ĐƠN HÀNG CHUYỂN KHOẢN (ĐƠN CHỜ CÓ THỂ TỰ HỦY SAU 60 PHÚT)
        public async Task<IActionResult> ThanhToanLaiChuyenKhoan(int donHangId)
        {
            var donHang = await _context.DonHangs.FindAsync(donHangId);
            var user = await _userManager.GetUserAsync(User);
            if (donHang == null || user == null || donHang.UserId != user.Id || donHang.TrangThai != TrangThaiDonHang.ChoThanhToan)
            {
                TempData["Error"] = "Đơn hàng không hợp lệ hoặc đã được xử lý!";
                return RedirectToAction("LichSuDonHang", "Profile");
            }

            // VietQR không thể thu hồi; nếu tiền về sau khi đơn tự hủy, admin cần đối soát thủ công.

            string addInfo = "EDUTECH " + donHang.Id;
            string bankId = "MB";
            string accountNo = "0362923085";
            string accountName = "LY TIEU BAO";
            string qrUrl = $"https://img.vietqr.io/image/{bankId}-{accountNo}-compact2.png?amount={donHang.ThanhTien}&addInfo={Uri.EscapeDataString(addInfo)}&accountName={Uri.EscapeDataString(accountName)}";

            ViewBag.DonHangId = donHang.Id;
            ViewBag.SoTien = donHang.ThanhTien;
            ViewBag.NoiDung = addInfo;
            ViewBag.QrUrl = qrUrl;
            ViewBag.TenNganHang = "MB Bank";
            ViewBag.SoTaiKhoan = accountNo;
            ViewBag.ChuTaiKhoan = accountName;

            return View("ThanhToanChuyenKhoan");
        }
    }
}