using Microsoft.AspNetCore.Mvc;
using WebKhoaHoc.Models;
using WebKhoaHoc.Data;
using Microsoft.AspNetCore.Authorization;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DanhMucController : Controller
    {
        private readonly AppDbContext _context;

        public DanhMucController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Hiển thị danh sách
        public IActionResult Index()
        {
            var danhMucs = _context.DanhMucs.ToList();
            ViewBag.TongDanhMuc = danhMucs.Count;
            ViewBag.TongDanhMucHienThi = danhMucs.Count(item => item.HienThi);
            return View(danhMucs);
        }

        // 2. Xử lý Thêm mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(DanhMuc model)
        {
            // Bỏ qua kiểm tra các trường liên kết (để tránh lỗi KhoaHocs is required)
            ModelState.Remove("KhoaHocs");
            if (string.IsNullOrWhiteSpace(model.MoTa))
            {
                ModelState.Remove(nameof(model.MoTa));
                model.MoTa = string.Empty;
            }

            if (ModelState.IsValid)
            {
                // Checkbox: Nếu có giá trị "true" gửi lên thì là true, ngược lại là false
                model.HienThi = Request.Form["HienThi"].ToString().ToLower() == "true";

                _context.DanhMucs.Add(model);
                _context.SaveChanges();

                if (IsAjaxRequest())
                    return Json(new { redirectUrl = "/Admin/DanhMuc" });

                TempData["Success"] = $"Đã thêm thành công danh mục: {model.TenDanhMuc}";
                return RedirectToAction("Index");
            }

            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            if (IsAjaxRequest())
                return BadRequest(new { message = string.IsNullOrWhiteSpace(errors) ? "Thông tin danh mục không hợp lệ." : errors });

            TempData["Error"] = "Lỗi: " + errors;
            return RedirectToAction("Index");
        }

        // 3. Xử lý Cập nhật (Sửa)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(DanhMuc model)
        {
            ModelState.Remove("KhoaHocs");
            if (string.IsNullOrWhiteSpace(model.MoTa))
            {
                ModelState.Remove(nameof(model.MoTa));
                model.MoTa = string.Empty;
            }

            if (ModelState.IsValid)
            {
                var dm = _context.DanhMucs.Find(model.Id);
                if (dm != null)
                {
                    dm.TenDanhMuc = model.TenDanhMuc;
                    dm.MoTa = model.MoTa;

                    // Checkbox: Đọc giá trị chuẩn xác
                    dm.HienThi = Request.Form["HienThi"].ToString().ToLower() == "true";

                    _context.SaveChanges();
                    if (IsAjaxRequest())
                        return Json(new { redirectUrl = "/Admin/DanhMuc" });

                    TempData["Success"] = $"Đã cập nhật danh mục: {model.TenDanhMuc}";
                }
                else if (IsAjaxRequest())
                {
                    return NotFound(new { message = "Không tìm thấy danh mục." });
                }
            }
            else
            {
                var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                if (IsAjaxRequest())
                    return BadRequest(new { message = string.IsNullOrWhiteSpace(errors) ? "Thông tin danh mục không hợp lệ." : errors });

                TempData["Error"] = "Lỗi cập nhật: " + errors;
            }
            return RedirectToAction("Index");
        }

        // 4. Xử lý Xóa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var dm = _context.DanhMucs.Find(id);
            if (dm == null)
            {
                if (IsAjaxRequest())
                    return NotFound(new { message = "Không tìm thấy danh mục." });
                return RedirectToAction("Index");
            }

            if (_context.KhoaHocs.Any(course => course.DanhMucId == id))
            {
                const string message = "Danh mục đang được khóa học sử dụng. Hãy chuyển các khóa học sang danh mục khác trước khi xóa.";
                if (IsAjaxRequest())
                    return Conflict(new { message });
                TempData["Error"] = message;
                return RedirectToAction("Index");
            }

            _context.DanhMucs.Remove(dm);
            _context.SaveChanges();
            if (IsAjaxRequest())
                return Json(new { redirectUrl = "/Admin/DanhMuc" });

            TempData["Success"] = "Đã xóa danh mục thành công!";
            return RedirectToAction("Index");
        }

        private bool IsAjaxRequest() =>
            string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
    }
}