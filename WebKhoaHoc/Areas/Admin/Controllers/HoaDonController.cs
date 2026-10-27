using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using System.Threading.Tasks;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class HoaDonController : Controller
    {
        private readonly AppDbContext _context;

        public HoaDonController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Hiển thị danh sách hóa đơn
        public IActionResult Index()
        {
            var donHangs = _context.DonHangs
                .Include(d => d.User)
                .Include(d => d.ChiTiets)
                    .ThenInclude(ct => ct.KhoaHoc)
                .OrderByDescending(d => d.NgayDat)
                .ToList();

            return View(donHangs);
        }

        // 2. Xem chi tiết hóa đơn
        public IActionResult ChiTiet(int id)
        {
            var donHang = _context.DonHangs
                .Include(d => d.User)
                .Include(d => d.MaGiamGia)
                .Include(d => d.ChiTiets)
                    .ThenInclude(ct => ct.KhoaHoc)
                .FirstOrDefault(d => d.Id == id);

            if (donHang == null) return NotFound();

            return View(donHang);
        }

        // 3. Duyệt đơn hàng thủ công (Dành cho đơn chờ thanh toán)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DuyetDonHang(int id)
        {
            var donHang = await _context.DonHangs
                .Include(d => d.ChiTiets)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (donHang != null && donHang.TrangThai == TrangThaiDonHang.ChoThanhToan)
            {
                // 1. Đổi trạng thái
                donHang.TrangThai = TrangThaiDonHang.DaThanhToan;
                donHang.NgayThanhToan = DateTime.Now;
                _context.Update(donHang);

                // 2. Cấp quyền học
                foreach (var item in donHang.ChiTiets)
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
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã duyệt đơn hàng và cấp quyền học thành công!";
            }
            else
            {
                TempData["Error"] = "Đơn hàng không hợp lệ hoặc đã được duyệt trước đó!";
            }
            return RedirectToAction("Index");
        }
    }
}