using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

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

        // 1. Hiển thị danh sách
        public IActionResult Index()
        {
            var list = _context.MaGiamGias.OrderByDescending(m => m.Id).ToList();
            return View(list);
        }

        // 2. Xử lý Thêm mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(MaGiamGia model)
        {
            // Bỏ qua lỗi liên kết với Đơn hàng
            ModelState.Remove("DonHangs");

            if (ModelState.IsValid)
            {
                // Xử lý Checkbox Kích hoạt
                model.KichHoat = Request.Form["KichHoat"].ToString().ToLower() == "true";

                _context.MaGiamGias.Add(model);
                _context.SaveChanges();
                TempData["Success"] = $"Đã thêm mã giảm giá: {model.Ma}";
                return RedirectToAction("Index");
            }

            var errors = string.Join("<br>", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            TempData["Error"] = "Lỗi: " + errors;
            return RedirectToAction("Index");
        }

        // 3. Xử lý Cập nhật (Sửa)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(MaGiamGia model)
        {
            ModelState.Remove("DonHangs");

            if (ModelState.IsValid)
            {
                var mg = _context.MaGiamGias.Find(model.Id);
                if (mg != null)
                {
                    mg.Ma = model.Ma;
                    mg.PhanTram = model.PhanTram;
                    mg.NgayBatDau = model.NgayBatDau;
                    mg.NgayHetHan = model.NgayHetHan;
                    mg.SoLuong = model.SoLuong;
                    mg.KichHoat = Request.Form["KichHoat"].ToString().ToLower() == "true";

                    _context.SaveChanges();
                    TempData["Success"] = $"Đã cập nhật mã: {model.Ma}";
                }
            }
            else
            {
                var errors = string.Join("<br>", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                TempData["Error"] = "Lỗi cập nhật: " + errors;
            }
            return RedirectToAction("Index");
        }

        // 4. Xử lý Xóa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var mg = _context.MaGiamGias.Find(id);
            if (mg != null)
            {
                _context.MaGiamGias.Remove(mg);
                _context.SaveChanges();
                TempData["Success"] = "Đã xóa mã giảm giá!";
            }
            return RedirectToAction("Index");
        }
    }
}