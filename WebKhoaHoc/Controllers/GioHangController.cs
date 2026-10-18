using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;

namespace WebKhoaHoc.Controllers
{
    [Authorize] // Bắt buộc đăng nhập mới được dùng giỏ hàng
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

            // Truyền sẵn thông tin user để điền vào form hóa đơn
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

            // Tìm mã trong DB với các điều kiện: đúng mã, đang kích hoạt, chưa hết hạn, còn số lượng
            var ma = _context.MaGiamGias.FirstOrDefault(m => m.Ma == maCode
                                                        && m.KichHoat == true
                                                        && m.NgayHetHan >= DateTime.Now
                                                        && m.SoLuong > 0);

            if (ma != null)
            {
                return Json(new { success = true, phanTram = ma.PhanTram, message = $"Áp dụng thành công! Giảm {ma.PhanTram}%" });
            }

            return Json(new { success = false, message = "Mã không hợp lệ hoặc đã hết hạn!" });
        }

        // 5. XỬ LÝ ĐẶT HÀNG (POST)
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
            int? maGiamGiaId = null;

            // 2. Kiểm tra mã giảm giá (nếu có nhập)
            if (!string.IsNullOrEmpty(maGiamGiaCode))
            {
                var ma = _context.MaGiamGias.FirstOrDefault(m => m.Ma == maGiamGiaCode && m.KichHoat == true && m.NgayHetHan >= DateTime.Now && m.SoLuong > 0);
                if (ma != null)
                {
                    soTienGiam = tongTienGoc * ma.PhanTram / 100;
                    maGiamGiaId = ma.Id;

                    // Giảm số lượng mã đi 1
                    ma.SoLuong -= 1;
                    _context.Update(ma);
                }
            }

            decimal thanhTien = tongTienGoc - soTienGiam;

            // 3. Tạo Đơn Hàng mới (Kèm thông tin hóa đơn)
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
                // Lưu thông tin hóa đơn
                HoTenNguoiNhan = hoTen,
                SoDienThoaiNguoiNhan = soDienThoai,
                EmailNguoiNhan = email,
                DiaChiXuatHoaDon = diaChi,
                GhiChu = "", // Đã sửa lỗi NULL trước đó
                MaGiaoDich = "MOCK-" + Guid.NewGuid().ToString().Substring(0, 8).ToUpper() // THÊM DÒNG NÀY ĐỂ TRÁNH LỖI NULL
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
    }
}