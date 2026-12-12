using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using System.Globalization;
using ClosedXML.Excel;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DoanhThuController : Controller
    {
        private readonly AppDbContext _context;

        public DoanhThuController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate)
        {
            // 1. Thiết lập thời gian mặc định (Tháng hiện tại)
            var start = startDate ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var end = endDate ?? DateTime.Today.AddDays(1);

            ViewBag.StartDate = start.ToString("yyyy-MM-dd");
            ViewBag.EndDate = end.ToString("yyyy-MM-dd");

            // 2. Lấy danh sách đơn hàng đã thanh toán trong khoảng thời gian
            var query = _context.DonHangs
                .Include(d => d.User)
                .Include(d => d.ChiTiets)
                    .ThenInclude(ct => ct.KhoaHoc)
                        .ThenInclude(k => k.DanhMuc)
                .Where(d => d.TrangThai == TrangThaiDonHang.DaThanhToan && d.NgayDat >= start && d.NgayDat < end);

            var donHangs = await query.OrderByDescending(d => d.NgayDat).ToListAsync();

            // 3. Tính toán các chỉ số tổng quan
            decimal tongDoanhThu = donHangs.Sum(d => d.ThanhTien);
            int tongDonHang = donHangs.Count;
            decimal doanhThuTrungBinh = tongDonHang > 0 ? tongDoanhThu / tongDonHang : 0;

            ViewBag.TongDoanhThu = tongDoanhThu;
            ViewBag.TongDonHang = tongDonHang;
            ViewBag.DoanhThuTrungBinh = doanhThuTrungBinh;

            // 4. Thống kê theo Phương thức thanh toán
            var thongKeThanhToan = donHangs
                .GroupBy(d => d.PhuongThucThanhToan ?? "Khác")
                .Select(g => new { PhuongThuc = g.Key, SoLuong = g.Count(), DoanhThu = g.Sum(d => d.ThanhTien) })
                .ToList();
            ViewBag.ThongKeThanhToan = thongKeThanhToan;

            // 5. Thống kê theo Danh mục khóa học
            var thongKeDanhMuc = donHangs
                .SelectMany(d => d.ChiTiets) // Lấy tất cả chi tiết đơn hàng
                .GroupBy(ct => ct.KhoaHoc.DanhMuc.TenDanhMuc)
                .Select(g => new {
                    TenDanhMuc = g.Key,
                    SoLuongBan = g.Count(),
                    DoanhThu = g.Sum(ct => ct.DonGia)
                })
                .OrderByDescending(x => x.DoanhThu)
                .ToList();
            ViewBag.ThongKeDanhMuc = thongKeDanhMuc;

            // 6. Dữ liệu cho Biểu đồ (Doanh thu theo ngày)
            var labels = new List<string>();
            var dataDoanhThu = new List<decimal>();

            int days = (int)(end - start).TotalDays;
            if (days <= 31) // Nếu khoảng thời gian dưới 1 tháng thì vẽ theo ngày
            {
                for (int i = 0; i < days; i++)
                {
                    var date = start.AddDays(i);
                    if (date >= DateTime.Today.AddDays(1)) break;

                    labels.Add(date.ToString("dd/MM"));
                    var dtNgay = donHangs.Where(d => d.NgayDat.Date == date).Sum(d => d.ThanhTien);
                    dataDoanhThu.Add(dtNgay);
                }
            }

            ViewBag.ChartLabels = System.Text.Json.JsonSerializer.Serialize(labels);
            ViewBag.ChartData = System.Text.Json.JsonSerializer.Serialize(dataDoanhThu);

            // 7. Danh sách đơn hàng chi tiết
            return View(donHangs);
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(DateTime? startDate, DateTime? endDate)
        {
            var start = startDate ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var end = endDate ?? DateTime.Today.AddDays(1);

            if (end < start)
            {
                (start, end) = (end, start);
            }

            var donHangs = await _context.DonHangs
                .AsNoTracking()
                .Include(d => d.ChiTiets)
                    .ThenInclude(ct => ct.KhoaHoc)
                .Where(d =>
                    d.TrangThai == TrangThaiDonHang.DaThanhToan &&
                    d.NgayDat >= start &&
                    d.NgayDat < end)
                .OrderByDescending(d => d.NgayDat)
                .ToListAsync();

            using var workbook = new XLWorkbook();
            var sheet = workbook.AddWorksheet("Báo cáo doanh thu");
            sheet.Cell(1, 1).Value = "BÁO CÁO DOANH THU";
            sheet.Range(1, 1, 1, 10).Merge();
            sheet.Range(1, 1, 1, 10).Style
                .Font.SetBold()
                .Font.SetFontSize(16)
                .Font.SetFontColor(XLColor.White);
            sheet.Range(1, 1, 1, 10).Style
                .Fill.SetBackgroundColor(XLColor.FromHtml("#198754"))
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            sheet.Cell(2, 1).Value = $"Kỳ báo cáo: {start:dd/MM/yyyy} - {end:dd/MM/yyyy}";
            sheet.Range(2, 1, 2, 10).Merge();
            sheet.Cell(2, 1).Style.Font.SetItalic().Font.SetFontColor(XLColor.FromHtml("#64748b"));

            var headers = new[]
            {
                "Mã đơn",
                "Ngày đặt",
                "Khách hàng",
                "Email",
                "Khóa học",
                "Phương thức thanh toán",
                "Mã giao dịch",
                "Tổng tiền",
                "Giảm giá",
                "Thành tiền"
            };
            for (var column = 1; column <= headers.Length; column++)
            {
                var cell = sheet.Cell(4, column);
                cell.Value = headers[column - 1];
                cell.Style.Font.SetBold().Font.SetFontColor(XLColor.White);
                cell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#0d6efd"));
                cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                cell.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
            }

            var rowNumber = 5;
            foreach (var donHang in donHangs)
            {
                var courseNames = donHang.ChiTiets.Any()
                    ? string.Join(" | ", donHang.ChiTiets
                        .Select(detail => detail.KhoaHoc?.TenKhoaHoc)
                        .Where(name => !string.IsNullOrWhiteSpace(name))
                        .Distinct())
                    : "Không có khóa học";

                sheet.Cell(rowNumber, 1).Value = $"#{donHang.Id:D5}";
                sheet.Cell(rowNumber, 2).Value = donHang.NgayDat;
                sheet.Cell(rowNumber, 2).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
                sheet.Cell(rowNumber, 3).Value = donHang.HoTenNguoiNhan ?? string.Empty;
                sheet.Cell(rowNumber, 4).Value = donHang.EmailNguoiNhan ?? string.Empty;
                sheet.Cell(rowNumber, 5).Value = courseNames;
                sheet.Cell(rowNumber, 6).Value = donHang.PhuongThucThanhToan ?? "Khác";
                sheet.Cell(rowNumber, 7).Value = donHang.MaGiaoDich ?? string.Empty;
                sheet.Cell(rowNumber, 8).Value = (double)donHang.TongTien;
                sheet.Cell(rowNumber, 9).Value = (double)donHang.SoTienGiam;
                sheet.Cell(rowNumber, 10).Value = (double)donHang.ThanhTien;

                for (var column = 8; column <= 10; column++)
                {
                    sheet.Cell(rowNumber, column).Style.NumberFormat.Format = "#,##0 \"đ\"";
                }
                rowNumber++;
            }

            if (rowNumber > 5)
            {
                sheet.Range(4, 1, rowNumber - 1, 10).SetAutoFilter();
                sheet.SheetView.FreezeRows(4);
            }

            sheet.Columns().AdjustToContents();
            sheet.Column(5).Width = Math.Min(sheet.Column(5).Width, 48);
            sheet.Column(4).Width = Math.Min(sheet.Column(4).Width, 32);
            sheet.Column(6).Width = Math.Min(sheet.Column(6).Width, 24);
            sheet.Rows().AdjustToContents();
            sheet.Row(1).Height = 28;

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            var fileName = $"bao-cao-doanh-thu-{start:yyyyMMdd}-{end:yyyyMMdd}.xlsx";
            return File(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }
    }
}