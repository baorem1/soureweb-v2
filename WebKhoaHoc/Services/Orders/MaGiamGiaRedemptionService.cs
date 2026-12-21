using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Services
{
    public enum MaGiamGiaRedemptionResult
    {
        Redeemed,
        AlreadyUsedByUser,
        OutOfStock
    }

    public sealed class MaGiamGiaRedemptionService
    {
        private readonly AppDbContext _context;

        public MaGiamGiaRedemptionService(AppDbContext context)
        {
            _context = context;
        }

        public Task<bool> HasUserRedeemedAsync(
            int maGiamGiaId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            return _context.DonHangs
                .AsNoTracking()
                .AnyAsync(order =>
                    order.MaGiamGiaId == maGiamGiaId &&
                    order.UserId == userId &&
                    order.TrangThai == TrangThaiDonHang.DaThanhToan,
                    cancellationToken);
        }

        public async Task<MaGiamGiaRedemptionResult> TryRedeemAsync(
            int maGiamGiaId,
            string userId,
            int? currentOrderId = null,
            CancellationToken cancellationToken = default)
        {
            if (_context.Database.CurrentTransaction == null)
                throw new InvalidOperationException("Voucher redemption must run inside the order transaction.");

            var affected = await _context.MaGiamGias
                .Where(code => code.Id == maGiamGiaId && code.SoLuong > 0)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(code => code.SoLuong, code => code.SoLuong - 1),
                    cancellationToken);
            if (affected == 0)
                return MaGiamGiaRedemptionResult.OutOfStock;

            var usedQuery = _context.DonHangs
                .AsNoTracking()
                .Where(order =>
                    order.MaGiamGiaId == maGiamGiaId &&
                    order.UserId == userId &&
                    order.TrangThai == TrangThaiDonHang.DaThanhToan);
            if (currentOrderId.HasValue)
                usedQuery = usedQuery.Where(order => order.Id != currentOrderId.Value);

            if (await usedQuery.AnyAsync(cancellationToken))
                return MaGiamGiaRedemptionResult.AlreadyUsedByUser;

            return MaGiamGiaRedemptionResult.Redeemed;
        }
    }
}
