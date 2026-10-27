using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;

namespace WebKhoaHoc.Controllers
{
    [Authorize]
    public class GioHangController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public GioHangController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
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
            var item = await _context.GioHangChiTiets.FindAsync(id);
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
            if (ma.NgayHetHan < DateTime.Now) return Json(new { success = false, message = "Mã này đã hết hạn sử dụng!" });
            if (ma.SoLuong <= 0) return Json(new { success = false, message = "Mã này đã hết lượt sử dụng!" });

            return Json(new { success = true, phanTram = ma.PhanTram, message = $"Áp dụng thành công! Giảm {ma.PhanTram}%" });
        }

        // 5. XỬ LÝ ĐẶT HÀNG (POST) - ĐÃ SỬA LỖI LƯU MÃ GIẢM GIÁ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XuLyThanhToan(string phuongThuc, string hoTen, string soDienThoai, string email, string diaChi, string maGiamGiaCode)
        {
            var user = await _userManager.GetUserAsync(User);
            var cartItems = _context.GioHangChiTiets
                .Include(g => g.KhoaHoc)
                .Where(g => g.UserId == user.Id)
                .ToList();

            if (cartItems.Count == 0) return RedirectToAction("Index", "Home");

            // 1. Tính toán tiền
            decimal tongTienGoc = cartItems.Sum(g => g.KhoaHoc.GiaBan);
            decimal soTienGiam = 0;
            int? maGiamGiaId = null; // Biến lưu ID mã giảm giá

            // 2. XỬ LÝ MÃ GIẢM GIÁ
            if (!string.IsNullOrEmpty(maGiamGiaCode))
            {
                // Tìm mã trong DB
                var ma = _context.MaGiamGias.FirstOrDefault(m => m.Ma == maGiamGiaCode);

                // Nếu mã tồn tại và hợp lệ
                if (ma != null && ma.KichHoat == true && ma.NgayHetHan >= DateTime.Now && ma.SoLuong > 0)
                {
                    soTienGiam = tongTienGoc * ma.PhanTram / 100;

                    // LƯU ID MÃ GIẢM GIÁ
                    maGiamGiaId = ma.Id;

                    // Trừ số lượng mã đi 1
                    ma.SoLuong -= 1;
                    _context.Update(ma);
                }
                else
                {
                    // Nếu mã không hợp lệ, hủy giao dịch
                    TempData["Error"] = "Mã giảm giá không hợp lệ hoặc đã hết lượt!";
                    return RedirectToAction("ThanhToan");
                }
            }

            decimal thanhTien = tongTienGoc - soTienGiam;

            // 3. Tạo Đơn Hàng mới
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

                // LƯU ID MÃ GIẢM GIÁ VÀO ĐƠN HÀNG
                MaGiamGiaId = maGiamGiaId,

                HoTenNguoiNhan = hoTen,
                SoDienThoaiNguoiNhan = soDienThoai,
                EmailNguoiNhan = email,
                DiaChiXuatHoaDon = diaChi,
                GhiChu = "",
                MaGiaoDich = "MOCK-" + Guid.NewGuid().ToString().Substring(0, 8).ToUpper()
            };
            _context.DonHangs.Add(donHang);
            await _context.SaveChangesAsync();

            // 4. Tạo Chi tiết đơn hàng và Cấp quyền học
            foreach (var item in cartItems)
            {
                _context.ChiTietDonHangs.Add(new ChiTietDonHang
                {
                    DonHangId = donHang.Id,
                    KhoaHocId = item.KhoaHocId,
                    DonGia = item.KhoaHoc.GiaBan
                });

                _context.DangKyKhoaHocs.Add(new DangKyKhoaHoc
                {
                    UserId = user.Id,
                    KhoaHocId = item.KhoaHocId,
                    DonHangId = donHang.Id,
                    NgayDangKy = DateTime.Now
                });
            }

            // 5. Xóa giỏ hàng
            _context.GioHangChiTiets.RemoveRange(cartItems);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Thanh toán thành công! Bạn đã sở hữu khóa học.";
            return RedirectToAction("KhoaHocCuaToi", "Profile");
        }

        // 6. ĐĂNG KÝ KHÓA HỌC MIỄN PHÍ (MỚI THÊM)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangKyMienPhi(int khoaHocId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            // Kiểm tra xem đã sở hữu chưa
            var daMua = _context.DangKyKhoaHocs.Any(d => d.UserId == user.Id && d.KhoaHocId == khoaHocId);
            if (daMua)
            {
                TempData["Error"] = "Bạn đã sở hữu khóa học này rồi!";
                return RedirectToAction("ChiTiet", "KhoaHoc", new { id = khoaHocId });
            }

            // Tạo đơn hàng ảo (giá 0) để lưu vào lịch sử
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

                // THÊM 2 DÒNG NÀY ĐỂ TRÁNH LỖI NULL
                GhiChu = "",
                DiaChiXuatHoaDon = "Không có (Khóa học miễn phí)"
            };
            _context.DonHangs.Add(donHang);
            await _context.SaveChangesAsync();

            // Thêm chi tiết đơn hàng
            _context.ChiTietDonHangs.Add(new ChiTietDonHang
            {
                DonHangId = donHang.Id,
                KhoaHocId = khoaHocId,
                DonGia = 0
            });

            // Cấp quyền học
            _context.DangKyKhoaHocs.Add(new DangKyKhoaHoc
            {
                UserId = user.Id,
                KhoaHocId = khoaHocId,
                DonHangId = donHang.Id,
                NgayDangKy = DateTime.Now
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = "Đăng ký khóa học miễn phí thành công! Bắt đầu học thôi.";
            return RedirectToAction("Index", "HocTap", new { id = khoaHocId });
        }
    }
}