using System.Data;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.Api;
using PayOS.Exceptions;

namespace WebKhoaHoc.Services;

public sealed class MobileOrderService : IMobileOrderService
{
    private readonly AppDbContext _dbContext;
    private readonly PayOSService _payOSService;

    public MobileOrderService(
        AppDbContext dbContext,
        PayOSService payOSService)
    {
        _dbContext = dbContext;
        _payOSService = payOSService;
    }

    public async Task<MobileOrderCreationResult> CreatePendingOrderAsync(
        string userId,
        int courseId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var course = await _dbContext.KhoaHocs
            .AsNoTracking()
            .Where(item => item.Id == courseId && item.TrangThai)
            .Select(item => new
            {
                item.Id,
                item.TenKhoaHoc,
                item.GiaGoc,
                item.GiaKhuyenMai,
                item.LaMienPhi
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (course is null)
            return new MobileOrderCreationResult(
                MobileOrderCreationStatus.CourseNotFound,
                null);

        var alreadyEnrolled = await _dbContext.DangKyKhoaHocs
            .AnyAsync(
                registration =>
                    registration.UserId == userId &&
                    registration.KhoaHocId == courseId,
                cancellationToken);
        if (alreadyEnrolled)
            return new MobileOrderCreationResult(
                MobileOrderCreationStatus.AlreadyEnrolled,
                null);

        var existingPendingOrder = await _dbContext.DonHangs
            .Include(order => order.ChiTiets)
            .FirstOrDefaultAsync(
                order =>
                    order.UserId == userId &&
                    (order.TrangThai == TrangThaiDonHang.ChoAdminDuyet ||
                     order.TrangThai == TrangThaiDonHang.ChoThanhToan) &&
                    order.ChiTiets.Any(item => item.KhoaHocId == courseId),
                cancellationToken);

        var user = await _dbContext.Users
            .AsNoTracking()
            .Where(item => item.Id == userId)
            .Select(item => new
            {
                item.HoTen,
                item.Email,
                item.PhoneNumber
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (user is null)
            return new MobileOrderCreationResult(
                MobileOrderCreationStatus.UserNotFound,
                null);

        var amount = course.LaMienPhi
            ? 0m
            : course.GiaKhuyenMai is > 0 &&
              course.GiaKhuyenMai < course.GiaGoc
                ? course.GiaKhuyenMai.Value
                : course.GiaGoc;

        var now = DateTime.Now;
        if (amount > 0 && existingPendingOrder is not null)
            return new MobileOrderCreationResult(
                MobileOrderCreationStatus.PendingOrderExists,
                null);

        if (amount > 0)
        {
            var pendingOrder = new DonHang
            {
                UserId = userId,
                NgayDat = now,
                TongTien = amount,
                SoTienGiam = 0,
                ThanhTien = amount,
                TrangThai = TrangThaiDonHang.ChoAdminDuyet,
                PhuongThucThanhToan = "Mobile (duyệt thủ công)",
                MaGiaoDich = $"MOB-{Guid.NewGuid():N}"[..16].ToUpperInvariant(),
                GhiChu = "Đơn thanh toán thử nghiệm, chưa phát sinh thu tiền. Chờ admin duyệt để cấp quyền học.",
                HoTenNguoiNhan = user.HoTen,
                EmailNguoiNhan = user.Email,
                SoDienThoaiNguoiNhan = user.PhoneNumber,
                ChiTiets =
                [
                    new ChiTietDonHang
                    {
                        KhoaHocId = course.Id,
                        DonGia = amount
                    }
                ]
            };

            _dbContext.DonHangs.Add(pendingOrder);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new MobileOrderCreationResult(
                MobileOrderCreationStatus.Created,
                MapOrder(pendingOrder));
        }

        var freeOrder = existingPendingOrder ?? new DonHang
        {
            UserId = userId,
            NgayDat = now,
            HoTenNguoiNhan = user.HoTen,
            EmailNguoiNhan = user.Email,
            SoDienThoaiNguoiNhan = user.PhoneNumber
        };
        freeOrder.TongTien = 0;
        freeOrder.SoTienGiam = 0;
        freeOrder.ThanhTien = 0;
        freeOrder.TrangThai = TrangThaiDonHang.DaThanhToan;
        freeOrder.PhuongThucThanhToan = "Miễn phí";
        freeOrder.NgayThanhToan = now;
        freeOrder.MaGiaoDich = $"FREE-{Guid.NewGuid():N}"[..16].ToUpperInvariant();
        freeOrder.GhiChu = string.Empty;
        freeOrder.HoTenNguoiNhan = user.HoTen;
        freeOrder.EmailNguoiNhan = user.Email;
        freeOrder.SoDienThoaiNguoiNhan = user.PhoneNumber;
        var freeOrderItem = freeOrder.ChiTiets?
            .FirstOrDefault(item => item.KhoaHocId == course.Id);
        if (freeOrderItem is null)
        {
            freeOrderItem = new ChiTietDonHang
            {
                KhoaHocId = course.Id,
                DonGia = 0
            };
            freeOrder.ChiTiets ??= [];
            freeOrder.ChiTiets.Add(freeOrderItem);
        }
        else
        {
            freeOrderItem.DonGia = 0;
        }

        if (existingPendingOrder is null)
            _dbContext.DonHangs.Add(freeOrder);

        _dbContext.DangKyKhoaHocs.Add(new DangKyKhoaHoc
        {
            UserId = userId,
            KhoaHocId = course.Id,
            DonHang = freeOrder,
            NgayDangKy = now
        });
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new MobileOrderCreationResult(
            MobileOrderCreationStatus.Created,
            MapOrder(freeOrder));
    }

    public async Task<MobilePaymentCreationResult> CreatePayOSPaymentAsync(
        string userId,
        int courseId,
        string returnBaseUrl,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var course = await _dbContext.KhoaHocs
            .AsNoTracking()
            .Where(item => item.Id == courseId && item.TrangThai)
            .Select(item => new
            {
                item.Id,
                item.TenKhoaHoc,
                item.GiaGoc,
                item.GiaKhuyenMai,
                item.LaMienPhi
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (course is null)
        {
            return new MobilePaymentCreationResult(
                MobilePaymentCreationStatus.CourseNotFound,
                null);
        }

        var alreadyEnrolled = await _dbContext.DangKyKhoaHocs
            .AnyAsync(
                registration =>
                    registration.UserId == userId &&
                    registration.KhoaHocId == courseId,
                cancellationToken);
        if (alreadyEnrolled)
        {
            return new MobilePaymentCreationResult(
                MobilePaymentCreationStatus.AlreadyEnrolled,
                null);
        }

        var existingPendingOrder = await _dbContext.DonHangs
            .AnyAsync(
                order =>
                    order.UserId == userId &&
                    order.TrangThai == TrangThaiDonHang.ChoThanhToan &&
                    order.ChiTiets.Any(item => item.KhoaHocId == courseId),
                cancellationToken);
        if (existingPendingOrder)
        {
            return new MobilePaymentCreationResult(
                MobilePaymentCreationStatus.PendingOrderExists,
                null);
        }

        var amount = course.LaMienPhi
            ? 0m
            : course.GiaKhuyenMai is > 0 &&
              course.GiaKhuyenMai < course.GiaGoc
                ? course.GiaKhuyenMai.Value
                : course.GiaGoc;
        if (amount <= 0 ||
            decimal.Truncate(amount) != amount ||
            amount > int.MaxValue)
        {
            return new MobilePaymentCreationResult(
                MobilePaymentCreationStatus.FreeCourse,
                null);
        }

        var user = await _dbContext.Users
            .AsNoTracking()
            .Where(item => item.Id == userId)
            .Select(item => new
            {
                item.HoTen,
                item.Email,
                item.PhoneNumber
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (user is null)
        {
            return new MobilePaymentCreationResult(
                MobilePaymentCreationStatus.UserNotFound,
                null);
        }

        var order = new DonHang
        {
            UserId = userId,
            NgayDat = DateTime.Now,
            TongTien = amount,
            SoTienGiam = 0,
            ThanhTien = amount,
            TrangThai = TrangThaiDonHang.ChoThanhToan,
            PhuongThucThanhToan = "VietQR (PayOS)",
            MaGiaoDich = "PAYOS-PENDING",
            GhiChu = string.Empty,
            HoTenNguoiNhan = user.HoTen,
            EmailNguoiNhan = user.Email,
            SoDienThoaiNguoiNhan = user.PhoneNumber,
            ChiTiets =
            [
                new ChiTietDonHang
                {
                    KhoaHocId = course.Id,
                    DonGia = amount
                }
            ]
        };

        _dbContext.DonHangs.Add(order);
        await _dbContext.SaveChangesAsync(cancellationToken);
        order.MaGiaoDich = $"PAYOS-{order.Id}";
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        try
        {
            _payOSService.ValidateConfiguration();
            var returnUrl =
                $"{returnBaseUrl.TrimEnd('/')}/GioHang/PayOSReturn?donHangId={order.Id}";
            var cancelUrl =
                $"{returnBaseUrl.TrimEnd('/')}/GioHang/PayOSReturn?donHangId={order.Id}&cancel=true";
            var checkoutUrl = await _payOSService.CreatePaymentLinkAsync(
                order.Id,
                checked((int)amount),
                $"SPACEX-VN DH {order.Id}",
                returnUrl,
                cancelUrl,
                cancellationToken);

            return new MobilePaymentCreationResult(
                MobilePaymentCreationStatus.Created,
                new MobilePaymentCreationResponse(
                    order.Id,
                    amount,
                    checkoutUrl,
                    "pendingPayment",
                    "Chờ thanh toán PayOS"));
        }
        catch (InvalidOperationException)
        {
            return new MobilePaymentCreationResult(
                MobilePaymentCreationStatus.PayOSConfigurationError,
                null);
        }
        catch (PayOSException)
        {
            return new MobilePaymentCreationResult(
                MobilePaymentCreationStatus.PayOSLinkError,
                null);
        }
    }

    public async Task<IReadOnlyList<MobileOrderResponse>> GetOrdersAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var orders = await _dbContext.DonHangs
            .AsNoTracking()
            .Where(order => order.UserId == userId)
            .Include(order => order.ChiTiets)
                .ThenInclude(item => item.KhoaHoc)
            .OrderByDescending(order => order.NgayDat)
            .ToListAsync(cancellationToken);

        return orders.Select(MapOrder).ToArray();
    }

    public async Task<MobileOrderResponse?> GetOrderAsync(
        string userId,
        int orderId,
        CancellationToken cancellationToken)
    {
        var order = await _dbContext.DonHangs
            .AsNoTracking()
            .Where(item => item.Id == orderId && item.UserId == userId)
            .Include(item => item.ChiTiets)
                .ThenInclude(item => item.KhoaHoc)
            .FirstOrDefaultAsync(cancellationToken);

        return order is null ? null : MapOrder(order);
    }

    private static MobileOrderResponse MapOrder(DonHang order)
    {
        var (statusCode, statusLabel) = order.TrangThai switch
        {
            TrangThaiDonHang.ChoThanhToan => ("pendingPayment", "Chờ thanh toán"),
            TrangThaiDonHang.ChoAdminDuyet => ("pendingApproval", "Chờ admin duyệt"),
            TrangThaiDonHang.DaThanhToan => ("paid", "Đã thanh toán"),
            TrangThaiDonHang.DaDuyet => ("approved", "Đã duyệt, đã cấp quyền học"),
            TrangThaiDonHang.DaHuy => ("cancelled", "Đã hủy"),
            _ => ("unknown", "Không xác định")
        };
        if (order.PhuongThucThanhToan == "Miễn phí" &&
            order.TrangThai == TrangThaiDonHang.DaThanhToan)
        {
            statusCode = "enrolled";
            statusLabel = "Đã đăng ký, đã cấp quyền học";
        }

        return new MobileOrderResponse(
            order.Id,
            new DateTimeOffset(order.NgayDat),
            order.ThanhTien,
            statusCode,
            statusLabel,
            order.PhuongThucThanhToan ?? string.Empty,
            order.GhiChu,
            order.ChiTiets
                .Select(item => new MobileOrderItemResponse(
                    item.KhoaHocId,
                    item.KhoaHoc?.TenKhoaHoc ?? "Khóa học",
                    item.DonGia))
                .ToArray());
    }
}
