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

        public DonHangTreoCleaner(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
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
                        // Tìm các đơn MoMo đang chờ thanh toán mà đã tạo quá 15 phút
                        var thoiGianHienTai = DateTime.Now;
                        var donHangTreos = await context.DonHangs
                            .Where(d => d.TrangThai == TrangThaiDonHang.ChoThanhToan
                                     && d.PhuongThucThanhToan == "Ví MoMo"
                                     && d.NgayDat < thoiGianHienTai.AddMinutes(-15))
                            .ToListAsync();

                        if (donHangTreos.Any())
                        {
                            foreach (var don in donHangTreos)
                            {
                                don.TrangThai = TrangThaiDonHang.DaHuy;
                                don.GhiChu = "Tự động hủy do quá hạn thanh toán (15 phút).";
                            }
                            context.UpdateRange(donHangTreos);
                            await context.SaveChangesAsync();
                        }
                    }
                    catch (Exception ex)
                    {
                        // Log lỗi nếu cần
                        Console.WriteLine("Lỗi quét đơn treo: " + ex.Message);
                    }
                }

                // Cứ mỗi 1 phút quét một lần
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }
}