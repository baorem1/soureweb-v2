using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Services;
using System.Threading.Tasks;
using System.Data;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class HoaDonController : Controller
    {
        private readonly AppDbContext _context;
        private readonly MaGiamGiaRedemptionService _maGiamGiaRedemptionService;

        public HoaDonController(AppDbContext context, MaGiamGiaRedemptionService maGiamGiaRedemptionService)
        {
            _context = context;
            _maGiamGiaRedemptionService = maGiamGiaRedemptionService;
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
            string? redemptionConflict = null;
            await using (var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted))
            {
                var donHang = await _context.DonHangs
                    .AsNoTracking()
                    .Include(d => d.ChiTiets)
                    .FirstOrDefaultAsync(d => d.Id == id);

                if (donHang == null || donHang.TrangThai != TrangThaiDonHang.ChoThanhToan)
                {
                    TempData["Error"] = "Đơn hàng không hợp lệ hoặc đã được duyệt trước đó!";
                    return RedirectToAction("Index");
                }

                var ngayThanhToan = DateTime.Now;
                var claimed = await _context.DonHangs
                    .Where(order => order.Id == id && order.TrangThai == TrangThaiDonHang.ChoThanhToan)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(order => order.TrangThai, TrangThaiDonHang.DaThanhToan)
                        .SetProperty(order => order.NgayThanhToan, ngayThanhToan));
                if (claimed == 0)
                {
                    TempData["Error"] = "Đơn hàng đã được xử lý trước đó.";
                    return RedirectToAction("Index");
                }

                if (donHang.MaGiamGiaId.HasValue)
                {
                    var redemption = await _maGiamGiaRedemptionService.TryRedeemAsync(
                        donHang.MaGiamGiaId.Value,
                        donHang.UserId,
                        donHang.Id);
                    if (redemption != MaGiamGiaRedemptionResult.Redeemed)
                    {
                        redemptionConflict = redemption == MaGiamGiaRedemptionResult.AlreadyUsedByUser
                            ? "tài khoản đã sử dụng mã này cho đơn hàng khác"
                            : "mã giảm giá đã hết lượt";
                        await transaction.RollbackAsync();
                    }
                }

                if (redemptionConflict == null)
                {
                    foreach (var item in donHang.ChiTiets)
                    {
                        var daDangKy = await _context.DangKyKhoaHocs.AnyAsync(
                            registration => registration.UserId == donHang.UserId &&
                                registration.KhoaHocId == item.KhoaHocId);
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

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    TempData["Success"] = "Đã duyệt đơn hàng, trừ lượt mã giảm giá và cấp quyền học thành công!";
                    return RedirectToAction("Index");
                }
            }

            var note = $"Chuyển khoản đã nhận tiền nhưng {redemptionConflict}; cần admin xử lý thủ công.";
            await _context.DonHangs
                .Where(order => order.Id == id && order.TrangThai == TrangThaiDonHang.ChoThanhToan)
                .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.GhiChu, note));
            TempData["Error"] = $"Đơn hàng chưa thể duyệt vì {redemptionConflict}. Đã đánh dấu để xử lý thủ công.";
            return RedirectToAction("Index");
        }
    }
}