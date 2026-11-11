using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace WebKhoaHoc.Services
{
    public class DonHangTreoCleaner : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<DonHangTreoCleaner> _logger;

        public DonHangTreoCleaner(
            IServiceProvider serviceProvider,
            ILogger<DonHangTreoCleaner> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    try
                    {
                        // Tìm các đơn MoMo đang chờ thanh toán quá 100 phút (1h40)
                        var thoiGianHienTai = DateTime.Now;
                        var donHangTreos = await context.DonHangs
                            .Include(d => d.MaGiamGia) // Lấy kèm mã giảm giá để hoàn lại
                            .Where(d => d.TrangThai == TrangThaiDonHang.ChoThanhToan
                                     && d.PhuongThucThanhToan.Contains("MoMo") // CHỈ QUÉT ĐƠN MOMO
                                     && d.NgayDat < thoiGianHienTai.AddMinutes(-100)) // 100 phút
                            .ToListAsync(stoppingToken);

                        if (donHangTreos.Any())
                        {
                            foreach (var don in donHangTreos)
                            {
                                don.TrangThai = TrangThaiDonHang.DaHuy;
                                don.GhiChu = "Tự động hủy do quá hạn thanh toán (100 phút).";

                                // HOÀN LẠI MÃ GIẢM GIÁ NẾU ĐÃ DÙNG
                                if (don.MaGiamGiaId.HasValue && don.MaGiamGia != null)
                                {
                                    don.MaGiamGia.SoLuong += 1; // Cộng trả lại 1 lượt
                                    context.Update(don.MaGiamGia);
                                }
                            }
                            context.UpdateRange(donHangTreos);
                            await context.SaveChangesAsync(stoppingToken);
                        }
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Lỗi quét đơn hàng thanh toán quá hạn.");
                    }
                }

                // Cứ mỗi 1 phút quét một lần
                try
                {
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}