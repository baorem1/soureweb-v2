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
                    var payOSService = scope.ServiceProvider.GetRequiredService<PayOSService>();

                    try
                    {
                        var hetHanLuc = DateTime.Now.AddHours(-1);
                        var donHangQuaHan = await context.DonHangs
                            .AsNoTracking()
                            .Where(d => d.TrangThai == TrangThaiDonHang.ChoThanhToan
                                     && d.NgayDat < hetHanLuc)
                            .Select(d => new { d.Id, d.MaGiaoDich })
                            .ToListAsync(stoppingToken);

                        foreach (var order in donHangQuaHan)
                        {
                            try
                            {
                                if (order.MaGiaoDich.StartsWith("PAYOS-", StringComparison.OrdinalIgnoreCase) &&
                                    !await payOSService.CancelPaymentLinkIfUnpaidAsync(order.Id, stoppingToken))
                                {
                                    _logger.LogWarning(
                                        "Đơn PayOS {OrderId} quá hạn nhưng link chưa xác nhận trạng thái hết hạn/hủy; giữ đơn để đối soát.",
                                        order.Id);
                                    continue;
                                }

                                var affectedRows = await context.DonHangs
                                    .Where(d => d.Id == order.Id &&
                                                d.TrangThai == TrangThaiDonHang.ChoThanhToan &&
                                                d.NgayDat < hetHanLuc)
                                    .ExecuteUpdateAsync(setters => setters
                                        .SetProperty(d => d.TrangThai, TrangThaiDonHang.DaHuy)
                                        .SetProperty(d => d.GhiChu, "Tự động hủy do quá hạn thanh toán (60 phút). Nếu tiền được chuyển sau hạn, cần admin đối soát."),
                                        stoppingToken);

                                if (affectedRows > 0)
                                {
                                    _logger.LogInformation(
                                        "Đã tự động hủy đơn hàng {OrderId} sau 60 phút chưa thanh toán.",
                                        order.Id);
                                }
                            }
                            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                            {
                                break;
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, "Lỗi tự động xử lý đơn quá hạn {OrderId}.", order.Id);
                            }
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