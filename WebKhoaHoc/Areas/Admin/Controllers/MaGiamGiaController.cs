using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Helpers;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using System.Linq;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class MaGiamGiaController : Controller
    {
        private readonly AppDbContext _context;

        public MaGiamGiaController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            // Lấy danh sách mã kèm theo số lượt đã dùng
            var list = _context.MaGiamGias
                .OrderByDescending(m => m.Id)
                .ToList();

            // Đếm số lượt đã dùng cho mỗi mã (dựa vào bảng DonHang)
            foreach (var item in list)
            {
                item.SoLuotDaDung = _context.DonHangs.Count(d =>
                    d.MaGiamGiaId == item.Id && d.TrangThai == TrangThaiDonHang.DaThanhToan);
            }
            ViewBag.TongVoucher = list.Count;
            ViewBag.TongVoucherHoatDong = list.Count(item =>
                item.KichHoat &&
                item.NgayBatDau <= DateTime.Now &&
                item.NgayHetHan >= DateTime.Now &&
                item.SoLuong > 0);

            return View(list);
        }

        // API lấy danh sách người dùng mã (Gọi bằng AJAX)
        [HttpGet]
        public IActionResult GetUsersUsedCode(int id)
        {
            var donHangs = _context.DonHangs
                .Include(d => d.User)
                .Where(d => d.MaGiamGiaId == id && d.TrangThai == TrangThaiDonHang.DaThanhToan)
                .OrderByDescending(d => d.NgayDat)
                .Select(d => new {
                    hoTen = d.HoTenNguoiNhan ?? d.User.HoTen,
                    email = d.EmailNguoiNhan ?? d.User.Email,
                    ngayDat = d.NgayDat.ToString("dd/MM/yyyy HH:mm"),
                    soTien = d.ThanhTien.ToString("N0") + " đ"
                })
                .ToList();

            return Json(donHangs);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(MaGiamGia model)
        {
            // Bỏ qua lỗi các trường liên kết
            ModelState.Remove("DonHangs");
            ModelState.Remove("SoLuotDaDung");

            if (ModelState.IsValid)
            {
                try
                {
                    model.KichHoat = Request.Form["KichHoat"].ToString().ToLower() == "true";
                    model.CongKhai = Request.Form["CongKhai"].ToString().ToLower() == "true";
                    _context.MaGiamGias.Add(model);
                    _context.SaveChanges();

                    TempData["Success"] = $"Đã thêm mã giảm giá: {model.Ma}";
                    return this.RedirectOrJson(nameof(Index));
                }
                catch (Exception ex)
                {
                    // Nếu có lỗi, in ra màn hình để biết lý do
                    return this.ErrorOrRedirect("Lỗi lưu Database: " + ex.Message, nameof(Index));
                }
            }

            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return this.ErrorOrRedirect("Lỗi dữ liệu: " + errors, nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(MaGiamGia model)
        {
            ModelState.Remove("DonHangs");
            ModelState.Remove("SoLuotDaDung");

            if (ModelState.IsValid)
            {
                var mg = _context.MaGiamGias.Find(model.Id);
                if (mg == null)
                    return this.ErrorOrRedirect(
                        "Không tìm thấy mã giảm giá.",
                        nameof(Index),
                        statusCode: StatusCodes.Status404NotFound);

                mg.Ma = model.Ma;
                mg.PhanTram = model.PhanTram;
                mg.NgayBatDau = model.NgayBatDau;
                mg.NgayHetHan = model.NgayHetHan;
                mg.SoLuong = model.SoLuong;
                mg.KichHoat = Request.Form["KichHoat"].ToString().ToLower() == "true";
                mg.CongKhai = Request.Form["CongKhai"].ToString().ToLower() == "true";

                _context.SaveChanges();
                TempData["Success"] = $"Đã cập nhật mã: {model.Ma}";
            }
            else
            {
                var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return this.ErrorOrRedirect("Lỗi cập nhật: " + errors, nameof(Index));
            }
            return this.RedirectOrJson(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var mg = await _context.MaGiamGias.FindAsync(id);
            if (mg != null)
            {
                var orderCount = await _context.DonHangs.CountAsync(order => order.MaGiamGiaId == id);
                if (orderCount > 0)
                    return VoucherDeletionConflict(orderCount);

                _context.MaGiamGias.Remove(mg);
                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    if (!await _context.DonHangs.AnyAsync(order => order.MaGiamGiaId == id))
                        throw;

                    orderCount = await _context.DonHangs.CountAsync(order => order.MaGiamGiaId == id);
                    return VoucherDeletionConflict(orderCount);
                }

                TempData["Success"] = "Đã xóa mã giảm giá!";
            }
            else
            {
                return this.ErrorOrRedirect(
                    "Không tìm thấy mã giảm giá.",
                    nameof(Index),
                    statusCode: StatusCodes.Status404NotFound);
            }
            return this.RedirectOrJson(nameof(Index));
        }

        private IActionResult VoucherDeletionConflict(int orderCount) =>
            this.ErrorOrRedirect(
                $"Không thể xóa mã giảm giá này vì đang được sử dụng trong {orderCount} đơn hàng. Hãy tắt kích hoạt mã để giữ nguyên lịch sử đơn hàng.",
                nameof(Index),
                statusCode: StatusCodes.Status409Conflict);
    }
}