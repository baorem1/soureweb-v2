using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using WebKhoaHoc.Services;
using System.IO;
using Newtonsoft.Json;

namespace WebKhoaHoc.Controllers
{
    [Authorize]
    public class GioHangController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly MoMoService _momoService;
        private readonly IConfiguration _config;
        private readonly IWebHostEnvironment _env;

        public GioHangController(AppDbContext context, UserManager<ApplicationUser> userManager, MoMoService momoService, IConfiguration config, IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _momoService = momoService;
            _config = config;
            _env = env;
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

            ViewBag.TongTien = cartItems.Sum(g => g.KhoaHoc.GiaBan);
            ViewBag.HoTen = user.HoTen;
            ViewBag.Email = user.Email;
            ViewBag.SoDienThoai = user.PhoneNumber;

            return View(cartItems);
        }

        // 4.1. API KIỂM TRA MÃ GIẢM GIÁ
        [HttpPost]
        public IActionResult KiemTraMaGiamGia(string maCode)
        {
            if (string.IsNullOrEmpty(maCode))
            {
                return Json(new { success = false, message = "Vui lòng nhập mã!" });
            }

            var ma = _context.MaGiamGias.FirstOrDefault(m => m.Ma == maCode);

            if (ma == null) return Json(new { success = false, message = "Mã không tồn tại!" });
            if (ma.KichHoat != true) return Json(new { success = false, message = "Mã này đã bị vô hiệu hóa!" });
            if (ma.NgayBatDau > DateTime.Now) return Json(new { success = false, message = "Mã này chưa đến thời gian sử dụng!" });
            if (ma.NgayHetHan < DateTime.Now) return Json(new { success = false, message = "Mã này đã hết hạn sử dụng!" });
            if (ma.SoLuong <= 0) return Json(new { success = false, message = "Mã này đã hết lượt sử dụng!" });

            return Json(new { success = true, phanTram = ma.PhanTram, message = $"Áp dụng thành công! Giảm {ma.PhanTram}%" });
        }

        // HÀM PHỤ TRỢ KIỂM TRA THÔNG TIN ĐẦU VÀO
        private bool KiemTraThongTin(string hoTen, string soDienThoai, string email)
        {
            return !string.IsNullOrWhiteSpace(hoTen) &&
                   !string.IsNullOrWhiteSpace(soDienThoai) &&
                   !string.IsNullOrWhiteSpace(email);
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
            var cartItems = _context.GioHangChiTiets.Include(g => g.KhoaHoc).Where(g => g.UserId == user.Id).ToList();
            if (cartItems.Count == 0) return RedirectToAction("Index", "Home");

            decimal tongTienGoc = cartItems.Sum(g => g.KhoaHoc.GiaBan);
            decimal soTienGiam = 0;
            int? maGiamGiaId = null;

            if (!string.IsNullOrEmpty(maGiamGiaCode))
            {
                var ma = _context.MaGiamGias.FirstOrDefault(m => m.Ma == maGiamGiaCode.Trim() && m.KichHoat && m.NgayBatDau <= DateTime.Now && m.NgayHetHan >= DateTime.Now && m.SoLuong > 0);
                if (ma != null)
                {
                    soTienGiam = tongTienGoc * ma.PhanTram / 100;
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
            _context.DonHangs.Add(donHang);
            await _context.SaveChangesAsync();

            if (maGiamGiaId.HasValue)
            {
                var ma = await _context.MaGiamGias.FindAsync(maGiamGiaId.Value);
                if (ma != null)
                {
                    ma.SoLuong -= 1;
                    _context.Update(ma);
                }
            }

            foreach (var item in cartItems)
            {
                _context.ChiTietDonHangs.Add(new ChiTietDonHang { DonHangId = donHang.Id, KhoaHocId = item.KhoaHocId, DonGia = item.KhoaHoc.GiaBan });
                _context.DangKyKhoaHocs.Add(new DangKyKhoaHoc { UserId = user.Id, KhoaHocId = item.KhoaHocId, DonHangId = donHang.Id, NgayDangKy = DateTime.Now });
            }

            _context.GioHangChiTiets.RemoveRange(cartItems);
            await _context.SaveChangesAsync();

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
            if (khoaHoc == null || (!khoaHoc.LaMienPhi && khoaHoc.GiaBan > 0))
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
            var cartItems = _context.GioHangChiTiets.Include(g => g.KhoaHoc).Where(g => g.UserId == user.Id).ToList();
            if (cartItems.Count == 0) return RedirectToAction("Index", "Home");

            decimal tongTienGoc = cartItems.Sum(g => g.KhoaHoc.GiaBan);
            decimal soTienGiam = 0;
            int? maGiamGiaId = null;

            if (!string.IsNullOrEmpty(maGiamGiaCode))
            {
                var ma = _context.MaGiamGias.FirstOrDefault(m => m.Ma == maGiamGiaCode.Trim() && m.KichHoat && m.NgayBatDau <= DateTime.Now && m.NgayHetHan >= DateTime.Now && m.SoLuong > 0);
                if (ma != null)
                {
                    soTienGiam = tongTienGoc * ma.PhanTram / 100;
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

            var user = await _userManager.GetUserAsync(User);
            var cartItems = _context.GioHangChiTiets.Include(g => g.KhoaHoc).Where(g => g.UserId == user.Id).ToList();
            if (cartItems.Count == 0) return RedirectToAction("Index", "Home");

            decimal tongTienGoc = cartItems.Sum(g => g.KhoaHoc.GiaBan);
            decimal soTienGiam = 0;
            int? maGiamGiaId = null;

            if (!string.IsNullOrEmpty(maGiamGiaCode))
            {
                var ma = _context.MaGiamGias.FirstOrDefault(m => m.Ma == maGiamGiaCode.Trim() && m.KichHoat && m.NgayBatDau <= DateTime.Now && m.NgayHetHan >= DateTime.Now && m.SoLuong > 0);
                if (ma != null)
                {
                    soTienGiam = tongTienGoc * ma.PhanTram / 100;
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

            string domain = _config["MoMo:BaseUrl"].TrimEnd('/');
            string returnUrl = $"{domain}/GioHang/MoMoReturn";
            string notifyUrl = $"{domain}/GioHang/MoMoIPN";

            try
            {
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
                        var donHang = await _context.DonHangs.FindAsync(donHangId);

                        if (donHang != null && donHang.TrangThai == TrangThaiDonHang.ChoThanhToan)
                        {
                            long amountPaid = data.amount;
                            if (amountPaid != (long)donHang.ThanhTien)
                            {
                                return BadRequest("Số tiền thanh toán không khớp!");
                            }

                            donHang.TrangThai = TrangThaiDonHang.DaThanhToan;
                            donHang.NgayThanhToan = DateTime.Now;
                            donHang.MaGiaoDich = data.transId.ToString();
                            _context.Update(donHang);

                            if (donHang.MaGiamGiaId.HasValue)
                            {
                                var ma = await _context.MaGiamGias.FindAsync(donHang.MaGiamGiaId.Value);
                                if (ma != null && ma.SoLuong > 0)
                                {
                                    ma.SoLuong -= 1;
                                    _context.Update(ma);
                                }
                            }

                            var chiTiets = _context.ChiTietDonHangs.Where(c => c.DonHangId == donHangId).ToList();
                            foreach (var item in chiTiets)
                            {
                                var daDangKy = _context.DangKyKhoaHocs.Any(d => d.UserId == donHang.UserId && d.KhoaHocId == item.KhoaHocId);
                                if (!daDangKy)
                                {
                                    _context.DangKyKhoaHocs.Add(new DangKyKhoaHoc
                                    {
                                        UserId = donHang.UserId,
                                        KhoaHocId = item.KhoaHocId,
                                        DonHangId = donHang.Id,
                                        NgayDangKy = DateTime.Now
                                    });
                                }
                            }

                            // XÓA GIỎ HÀNG KHI MOMO BÁO THÀNH CÔNG
                            var khoaHocIdsTrongDon = chiTiets.Select(c => c.KhoaHocId).ToList();
                            var cartItems = _context.GioHangChiTiets
                                .Where(g => g.UserId == donHang.UserId && khoaHocIdsTrongDon.Contains(g.KhoaHocId))
                                .ToList();
                            if (cartItems.Any())
                            {
                                _context.GioHangChiTiets.RemoveRange(cartItems);
                            }

                            await _context.SaveChangesAsync();
                        }
                    }
                }
                return NoContent();
            }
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

            // KIỂM TRA QUÁ 100 PHÚT (1h40)
            if (donHang.NgayDat.AddMinutes(100) < DateTime.Now)
            {
                TempData["Error"] = "Đơn hàng đã quá hạn thanh toán. Vui lòng đặt lại đơn mới!";
                return RedirectToAction("LichSuDonHang", "Profile");
            }

            string orderId = $"{donHang.Id}_{DateTime.Now.Ticks}";
            string orderInfo = $"Thanh toan lai don hang #{donHang.Id} - EduTech";
            long amount = (long)donHang.ThanhTien;

            string domain = _config["MoMo:BaseUrl"].TrimEnd('/');
            string returnUrl = $"{domain}/GioHang/MoMoReturn";
            string notifyUrl = $"{domain}/GioHang/MoMoIPN";

            try
            {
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

        // 12. THANH TOÁN LẠI ĐƠN HÀNG CHUYỂN KHOẢN (KHÔNG BAO GIỜ BỊ HỦY)
        public async Task<IActionResult> ThanhToanLaiChuyenKhoan(int donHangId)
        {
            var donHang = await _context.DonHangs.FindAsync(donHangId);
            var user = await _userManager.GetUserAsync(User);
            if (donHang == null || user == null || donHang.UserId != user.Id || donHang.TrangThai != TrangThaiDonHang.ChoThanhToan)
            {
                TempData["Error"] = "Đơn hàng không hợp lệ hoặc đã được xử lý!";
                return RedirectToAction("LichSuDonHang", "Profile");
            }

            // ĐÃ XÓA ĐOẠN KIỂM TRA THỜI GIAN Ở ĐÂY VÌ VIETQR KHÔNG BAO GIỜ BỊ HỦY TỰ ĐỘNG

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