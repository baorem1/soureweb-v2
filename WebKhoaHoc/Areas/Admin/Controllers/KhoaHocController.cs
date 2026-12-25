using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebKhoaHoc.Data;
using WebKhoaHoc.Helpers;
using WebKhoaHoc.Models;
using WebKhoaHoc.Services;
using System.IO;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class KhoaHocController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;
        private readonly IFacebookPagePostService _facebookPagePostService;
        private readonly ThongBaoService _thongBaoService;

        public KhoaHocController(
            AppDbContext context,
            IWebHostEnvironment hostEnvironment,
            IFacebookPagePostService facebookPagePostService,
            ThongBaoService thongBaoService)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
            _facebookPagePostService = facebookPagePostService;
            _thongBaoService = thongBaoService;
        }

        // 1. Hiển thị danh sách (Lấy kèm Chương, Bài học, Tài liệu để làm Popup)
        public async Task<IActionResult> Index(
            string? q,
            int? danhMucId,
            int? giangVienId,
            bool? trangThai,
            bool? laMienPhi)
        {
            var query = _context.KhoaHocs
                .Include(k => k.DanhMuc)
                .Include(k => k.GiangVien)
                .Include(k => k.ChuongHocs)
                    .ThenInclude(c => c.BaiHocs)
                        .ThenInclude(b => b.TaiLieus)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var keyword = q.Trim().ToLower();
                query = query.Where(k =>
                    k.TenKhoaHoc.ToLower().Contains(keyword) ||
                    k.DanhMuc.TenDanhMuc.ToLower().Contains(keyword) ||
                    k.GiangVien.HoTen.ToLower().Contains(keyword));
            }
            if (danhMucId.HasValue)
                query = query.Where(k => k.DanhMucId == danhMucId.Value);
            if (giangVienId.HasValue)
                query = query.Where(k => k.GiangVienId == giangVienId.Value);
            if (trangThai.HasValue)
                query = query.Where(k => k.TrangThai == trangThai.Value);
            if (laMienPhi.HasValue)
                query = query.Where(k => k.LaMienPhi == laMienPhi.Value);

            var list = await query
                .OrderByDescending(k => k.Id)
                .ToListAsync();

            var soHocVienTheoKhoaHoc = list.ToDictionary(k => k.Id, _ => 0);
            var soLuongDangKy = await _context.DangKyKhoaHocs
                .GroupBy(d => d.KhoaHocId)
                .Select(g => new
                {
                    KhoaHocId = g.Key,
                    SoLuong = g.Select(d => d.UserId).Distinct().Count()
                })
                .ToListAsync();

            foreach (var dangKy in soLuongDangKy)
            {
                if (soHocVienTheoKhoaHoc.ContainsKey(dangKy.KhoaHocId))
                {
                    soHocVienTheoKhoaHoc[dangKy.KhoaHocId] = dangKy.SoLuong;
                }
            }

            ViewBag.SoHocVienTheoKhoaHoc = soHocVienTheoKhoaHoc;
            ViewBag.Search = q;
            ViewBag.DanhMucId = danhMucId;
            ViewBag.GiangVienId = giangVienId;
            ViewBag.TrangThai = trangThai;
            ViewBag.LaMienPhi = laMienPhi;
            ViewBag.DanhMucs = await _context.DanhMucs.OrderBy(x => x.TenDanhMuc).ToListAsync();
            ViewBag.GiangViens = await _context.GiangViens.OrderBy(x => x.HoTen).ToListAsync();
            ViewBag.TongKhoaHoc = await _context.KhoaHocs.CountAsync();
            ViewBag.TongKhoaHocHienThi = await _context.KhoaHocs.CountAsync(course => course.TrangThai);
            return View(list);
        }

        // 2. GET: Thêm mới
        public IActionResult Create()
        {
            return View();
        }

        // 3. POST: Xử lý Thêm mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(UploadFileValidator.MaxImageSize + 128 * 1024)]
        public async Task<IActionResult> Create(KhoaHoc model, IFormFile? fileAnhBia)
        {
            var imageUpload = fileAnhBia == null ? null : await UploadFileValidator.ValidateImageAsync(fileAnhBia);
            if (imageUpload != null && !imageUpload.IsValid)
            {
                if (IsAjaxRequest())
                    return BadRequest(new { message = imageUpload.Error });
                TempData["Error"] = imageUpload.Error;
                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.Slug))
            {
                ModelState.Remove(nameof(model.Slug));
                model.Slug = CreateSlug(model.TenKhoaHoc);
            }

            if (string.IsNullOrWhiteSpace(model.MoTaNgan))
            {
                ModelState.Remove(nameof(model.MoTaNgan));
                model.MoTaNgan = string.Empty;
            }

            // Bỏ qua lỗi các trường liên kết
            ModelState.Remove("DanhMuc");
            ModelState.Remove("GiangVien");
            ModelState.Remove("ChuongHocs");
            ModelState.Remove("ChiTietDonHangs");
            ModelState.Remove("DangKyKhoaHocs");
            ModelState.Remove("DanhGias");
            ModelState.Remove(nameof(model.BinhLuans));
            ModelState.Remove("GioHangChiTiets");
            ModelState.Remove("KienThucAIs");
            ModelState.Remove("AnhBia");
            ModelState.Remove("MoTaChiTiet");
            model.MoTaChiTiet ??= string.Empty;

            if (await _context.KhoaHocs.AnyAsync(k => k.Slug == model.Slug))
                ModelState.AddModelError(nameof(model.Slug), "Slug này đã được sử dụng cho một khóa học khác.");

            if (ModelState.IsValid)
            {
                // Xử lý logic Miễn phí
                model.LaMienPhi = Request.Form["LaMienPhi"].ToString().ToLower() == "true";
                if (model.LaMienPhi)
                {
                    model.GiaGoc = 0;
                    model.GiaKhuyenMai = 0;
                }

                if (imageUpload != null)
                {
                    var fileName = await UploadFileValidator.SaveAsync(
                        imageUpload, Path.Combine(_hostEnvironment.WebRootPath, "uploads", "khoahoc"));
                    model.AnhBia = "/uploads/khoahoc/" + fileName;
                }

                _context.KhoaHocs.Add(model);
                await _context.SaveChangesAsync();
                if (model.TrangThai)
                {
                    await _thongBaoService.NotifyCoursePublishedAsync(model, HttpContext.RequestAborted);
                    await _facebookPagePostService.QueueCoursePublishedPostAsync(
                        model,
                        User.FindFirstValue(ClaimTypes.NameIdentifier));
                }
                if (IsAjaxRequest())
                    return Json(new { redirectUrl = "/Admin/KhoaHoc" });

                TempData["Success"] = "Thêm khóa học thành công!";
                return RedirectToAction("Index");
            }

            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            if (IsAjaxRequest())
                return BadRequest(new { message = string.IsNullOrWhiteSpace(errors) ? "Thông tin khóa học không hợp lệ." : errors });

            TempData["Error"] = "Lỗi: " + errors;
            return View(model);
        }

        // 4. GET: Hiển thị form Sửa
        public IActionResult Edit(int id)
        {
            var kh = _context.KhoaHocs.Find(id);
            if (kh == null) return NotFound();
            return View(kh);
        }

        // 5. POST: Xử lý Sửa
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(UploadFileValidator.MaxImageSize + 128 * 1024)]
        public async Task<IActionResult> Edit(KhoaHoc model, IFormFile? fileAnhBia)
        {
            var imageUpload = fileAnhBia == null ? null : await UploadFileValidator.ValidateImageAsync(fileAnhBia);
            if (imageUpload != null && !imageUpload.IsValid)
            {
                if (IsAjaxRequest())
                    return BadRequest(new { message = imageUpload.Error });
                TempData["Error"] = imageUpload.Error;
                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.Slug))
            {
                ModelState.Remove(nameof(model.Slug));
                model.Slug = CreateSlug(model.TenKhoaHoc);
            }

            if (string.IsNullOrWhiteSpace(model.MoTaNgan))
            {
                ModelState.Remove(nameof(model.MoTaNgan));
                model.MoTaNgan = string.Empty;
            }

            ModelState.Remove("DanhMuc");
            ModelState.Remove("GiangVien");
            ModelState.Remove("ChuongHocs");
            ModelState.Remove("ChiTietDonHangs");
            ModelState.Remove("DangKyKhoaHocs");
            ModelState.Remove("DanhGias");
            ModelState.Remove(nameof(model.BinhLuans));
            ModelState.Remove("GioHangChiTiets");
            ModelState.Remove("KienThucAIs");
            ModelState.Remove("AnhBia");
            ModelState.Remove("MoTaChiTiet");
            model.MoTaChiTiet ??= string.Empty;

            if (await _context.KhoaHocs.AnyAsync(k => k.Id != model.Id && k.Slug == model.Slug))
                ModelState.AddModelError(nameof(model.Slug), "Slug này đã được sử dụng cho một khóa học khác.");

            if (ModelState.IsValid)
            {
                var kh = await _context.KhoaHocs.FindAsync(model.Id);
                if (kh != null)
                {
                    var isPublishingNow = !kh.TrangThai && model.TrangThai;
                    // Xử lý logic Miễn phí
                    model.LaMienPhi = Request.Form["LaMienPhi"].ToString().ToLower() == "true";
                    if (model.LaMienPhi)
                    {
                        model.GiaGoc = 0;
                        model.GiaKhuyenMai = 0;
                    }

                    kh.TenKhoaHoc = model.TenKhoaHoc;
                    kh.Slug = model.Slug;
                    kh.MoTaNgan = model.MoTaNgan;
                    kh.MoTaChiTiet = model.MoTaChiTiet;
                    kh.ThoiLuong = model.ThoiLuong;
                    kh.GiaGoc = model.GiaGoc;
                    kh.GiaKhuyenMai = model.GiaKhuyenMai;
                    kh.LaMienPhi = model.LaMienPhi; // Lưu trạng thái miễn phí
                    kh.DanhMucId = model.DanhMucId;
                    kh.GiangVienId = model.GiangVienId;
                    kh.CapDo = model.CapDo;
                    kh.TrangThai = model.TrangThai;
                    kh.NoiBat = model.NoiBat;

                    if (imageUpload != null)
                    {
                        var fileName = await UploadFileValidator.SaveAsync(
                            imageUpload, Path.Combine(_hostEnvironment.WebRootPath, "uploads", "khoahoc"));
                        kh.AnhBia = "/uploads/khoahoc/" + fileName;
                    }

                    await _context.SaveChangesAsync();
                    if (isPublishingNow)
                    {
                        await _thongBaoService.NotifyCoursePublishedAsync(kh, HttpContext.RequestAborted);
                        await _facebookPagePostService.QueueCoursePublishedPostAsync(
                            kh,
                            User.FindFirstValue(ClaimTypes.NameIdentifier));
                    }
                    if (IsAjaxRequest())
                        return Json(new { redirectUrl = "/Admin/KhoaHoc" });

                    TempData["Success"] = "Cập nhật khóa học thành công!";
                    return RedirectToAction("Index");
                }

                if (IsAjaxRequest())
                    return NotFound(new { message = "Không tìm thấy khóa học." });
            }

            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            if (IsAjaxRequest())
                return BadRequest(new { message = string.IsNullOrWhiteSpace(errors) ? "Thông tin khóa học không hợp lệ." : errors });

            TempData["Error"] = "Lỗi: " + errors;
            return View(model);
        }

        // 6. POST: Xử lý Xóa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var kh = await _context.KhoaHocs.FirstOrDefaultAsync(course => course.Id == id, cancellationToken);
            if (kh != null)
            {
                var hasOrders = await _context.ChiTietDonHangs.AnyAsync(item => item.KhoaHocId == id, cancellationToken) ||
                    await _context.DangKyKhoaHocs.AnyAsync(item => item.KhoaHocId == id, cancellationToken);
                if (hasOrders)
                {
                    const string message = "Không thể xóa khóa học đã phát sinh đơn hàng hoặc học viên đăng ký. Hãy ẩn khóa học thay vì xóa.";
                    if (IsAjaxRequest())
                        return Conflict(new { message });

                    TempData["Error"] = message;
                    return RedirectToAction("Index");
                }

                await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
                await _thongBaoService.DeleteCoursePublishedNotificationsAsync(id, cancellationToken);
                _context.KhoaHocs.Remove(kh);
                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                if (IsAjaxRequest())
                    return Json(new { redirectUrl = "/Admin/KhoaHoc" });

                TempData["Success"] = "Đã xóa khóa học thành công!";
            }
            else if (IsAjaxRequest())
            {
                return NotFound(new { message = "Không tìm thấy khóa học." });
            }

            return RedirectToAction("Index");
        }

        private bool IsAjaxRequest() =>
            string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

        private static string CreateSlug(string? title) =>
            string.IsNullOrWhiteSpace(title)
                ? string.Empty
                : title.Trim().ToLowerInvariant().Replace(" ", "-").Replace("đ", "d");
    }
}