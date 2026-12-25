using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Helpers;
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
        private readonly ThongBaoService _thongBaoService;

        public HoaDonController(
            AppDbContext context,
            MaGiamGiaRedemptionService maGiamGiaRedemptionService,
            ThongBaoService thongBaoService)
        {
            _context = context;
            _maGiamGiaRedemptionService = maGiamGiaRedemptionService;
            _thongBaoService = thongBaoService;
        }

        // 1. Hiển thị danh sách hóa đơn
        public IActionResult Index(string? q, TrangThaiDonHang? trangThai, string? thanhToan)
        {
            var query = _context.DonHangs
                .Include(d => d.User)
                .Include(d => d.ChiTiets)
                    .ThenInclude(ct => ct.KhoaHoc)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var keyword = q.Trim().ToLower();
                query = query.Where(d =>
                    d.Id.ToString().Contains(keyword) ||
                    (d.HoTenNguoiNhan != null && d.HoTenNguoiNhan.ToLower().Contains(keyword)) ||
                    (d.EmailNguoiNhan != null && d.EmailNguoiNhan.ToLower().Contains(keyword)) ||
                    d.MaGiaoDich.ToLower().Contains(keyword));
            }
            if (trangThai.HasValue)
                query = query.Where(d => d.TrangThai == trangThai.Value);
            if (!string.IsNullOrWhiteSpace(thanhToan))
                query = query.Where(d => d.PhuongThucThanhToan.ToLower().Contains(thanhToan.Trim().ToLower()));

            var donHangs = query.OrderByDescending(d => d.NgayDat).ToList();
            ViewBag.Search = q;
            ViewBag.TrangThai = trangThai;
            ViewBag.ThanhToan = thanhToan;
            ViewBag.TongHoaDon = _context.DonHangs.Count();
            ViewBag.TongDaThanhToan = _context.DonHangs
                .Count(order => order.TrangThai == TrangThaiDonHang.DaThanhToan);
            ViewBag.TongChoThanhToan = _context.DonHangs
                .Count(order => order.TrangThai == TrangThaiDonHang.ChoThanhToan);
            ViewBag.TongDaHuy = _context.DonHangs
                .Count(order => order.TrangThai == TrangThaiDonHang.DaHuy);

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
            var isTemporaryOrder = false;
            var isExpiredPaymentReconciliation = false;
            await using (var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted))
            {
                var donHang = await _context.DonHangs
                    .AsNoTracking()
                    .Include(d => d.ChiTiets)
                    .FirstOrDefaultAsync(d => d.Id == id);

                isExpiredPaymentReconciliation = donHang is { TrangThai: TrangThaiDonHang.DaHuy } &&
                    (donHang.GhiChu.StartsWith("Tự động hủy do quá hạn thanh toán", StringComparison.Ordinal) ||
                     donHang.GhiChu.StartsWith("PAYOS-LATE-PAID:", StringComparison.Ordinal) ||
                     donHang.GhiChu.StartsWith("MOMO-LATE-PAID:", StringComparison.Ordinal));
                if (donHang == null ||
                    (donHang.TrangThai is not (
                        TrangThaiDonHang.ChoThanhToan or
                        TrangThaiDonHang.ChoAdminDuyet) &&
                     !isExpiredPaymentReconciliation))
                {
                    return this.ErrorOrRedirect(
                        "Đơn hàng không hợp lệ hoặc đã được duyệt trước đó!",
                        nameof(Index),
                        statusCode: StatusCodes.Status409Conflict);
                }

                isTemporaryOrder =
                    donHang.TrangThai == TrangThaiDonHang.ChoAdminDuyet;
                var ngayThanhToan = DateTime.Now;
                var orderToApprove = _context.DonHangs
                    .Where(order =>
                        order.Id == id &&
                        order.TrangThai == donHang.TrangThai);
                var claimed = isTemporaryOrder
                    ? await orderToApprove.ExecuteUpdateAsync(setters => setters
                        .SetProperty(order => order.TrangThai, TrangThaiDonHang.DaDuyet))
                    : isExpiredPaymentReconciliation
                    ? await orderToApprove.ExecuteUpdateAsync(setters => setters
                        .SetProperty(order => order.TrangThai, TrangThaiDonHang.DaThanhToan)
                        .SetProperty(order => order.NgayThanhToan, ngayThanhToan)
                        .SetProperty(order => order.GhiChu, "Admin đã đối soát và xác nhận nhận tiền sau khi đơn tự hủy quá hạn."))
                    : await orderToApprove.ExecuteUpdateAsync(setters => setters
                        .SetProperty(order => order.TrangThai, TrangThaiDonHang.DaThanhToan)
                        .SetProperty(order => order.NgayThanhToan, ngayThanhToan));
                if (claimed == 0)
                {
                    return this.ErrorOrRedirect(
                        "Đơn hàng đã được xử lý trước đó.",
                        nameof(Index),
                        statusCode: StatusCodes.Status409Conflict);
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

                    if (!isTemporaryOrder)
                    {
                        await _thongBaoService.AddIfMissingAsync(
                            donHang.UserId,
                            LoaiThongBao.ThanhToanThanhCong,
                            "Thanh toán thành công",
                            $"Đơn hàng #{donHang.Id} đã được xác nhận thanh toán. Bạn có thể bắt đầu học ngay.",
                            "/Profile/LichSuDonHang",
                            $"payment-order:{donHang.Id}",
                            donHang.Id,
                            HttpContext.RequestAborted);
                    }
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    TempData["Success"] = isTemporaryOrder
                        ? "Đã duyệt đơn thử nghiệm và cấp quyền học; đơn không được ghi nhận doanh thu."
                        : isExpiredPaymentReconciliation
                        ? "Đã đối soát khoản tiền về muộn, xác nhận thanh toán và cấp quyền học."
                        : "Đã duyệt đơn hàng, trừ lượt mã giảm giá và cấp quyền học thành công!";
                    return this.RedirectOrJson(nameof(Index));
                }
            }

            var note = isTemporaryOrder
                ? $"Đơn thử nghiệm cần xử lý thủ công vì {redemptionConflict}."
                : isExpiredPaymentReconciliation
                ? $"Tự động hủy do quá hạn thanh toán; tiền đã được đối soát nhưng {redemptionConflict}; cần admin xử lý thủ công."
                : $"Chuyển khoản đã nhận tiền nhưng {redemptionConflict}; cần admin xử lý thủ công.";
            var pendingStatus = isTemporaryOrder
                ? TrangThaiDonHang.ChoAdminDuyet
                : isExpiredPaymentReconciliation
                ? TrangThaiDonHang.DaHuy
                : TrangThaiDonHang.ChoThanhToan;
            await _context.DonHangs
                .Where(order => order.Id == id && order.TrangThai == pendingStatus)
                .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.GhiChu, note));
            return this.ErrorOrRedirect(
                $"Đơn hàng chưa thể duyệt vì {redemptionConflict}. Đã đánh dấu để xử lý thủ công.",
                nameof(Index),
                statusCode: StatusCodes.Status409Conflict);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HuyDonHang(int id)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
            var donHang = await _context.DonHangs
                .FirstOrDefaultAsync(order => order.Id == id);

            if (donHang == null)
            {
                return this.ErrorOrRedirect(
                    "Không tìm thấy đơn hàng.",
                    nameof(Index),
                    statusCode: StatusCodes.Status404NotFound);
            }

            if (donHang.TrangThai is not (
                TrangThaiDonHang.ChoThanhToan or
                TrangThaiDonHang.ChoAdminDuyet or
                TrangThaiDonHang.DaDuyet))
            {
                return this.ErrorOrRedirect(
                    "Chỉ có thể hủy đơn chưa thanh toán hoặc chưa hoàn tất.",
                    nameof(Index),
                    statusCode: StatusCodes.Status409Conflict);
            }

            if (donHang.TrangThai == TrangThaiDonHang.DaDuyet)
            {
                var enrollments = await _context.DangKyKhoaHocs
                    .Where(registration => registration.DonHangId == donHang.Id)
                    .ToListAsync();
                _context.DangKyKhoaHocs.RemoveRange(enrollments);
            }

            donHang.TrangThai = TrangThaiDonHang.DaHuy;
            donHang.GhiChu = "Admin đã hủy đơn hàng.";
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["Success"] = $"Đã hủy đơn hàng #{id:D5}.";
            return this.RedirectOrJson(nameof(Index));
        }
    }
}