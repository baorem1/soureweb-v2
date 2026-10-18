using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")] // Lưu ý: Identity thường viết hoa chữ Admin, hãy chắc chắn Role của bạn đã tạo đúng tên
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DashboardController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Admin/Dashboard
        public async Task<IActionResult> Index()
        {
            // 1. Thống kê số liệu cơ bản
            ViewBag.TongKhoaHoc = await _context.KhoaHocs.CountAsync();

            // Đếm số học viên: Dùng UserManager để đếm user có Role là "Student"
            var usersInRole = await _userManager.GetUsersInRoleAsync("Student");
            ViewBag.TongHocVien = usersInRole.Count;

            // 2. Tính doanh thu (Dựa vào bảng DonHang mới)
            // Lấy tổng tiền của các đơn hàng đã thanh toán thành công
            // (Giả sử trạng thái thanh toán thành công là DaThanhToan = 1 trong file Enums.cs của bạn)
            decimal doanhThu = 0;
            var donHangs = await _context.DonHangs
                .Where(d => d.TrangThai == TrangThaiDonHang.DaThanhToan)
                .ToListAsync();

            if (donHangs.Any())
            {
                doanhThu = donHangs.Sum(d => d.ThanhTien);
            }

            // Format tiền tệ VNĐ
            ViewBag.TongDoanhThu = string.Format("{0:N0} đ", doanhThu);

            return View();
        }
    }
}