using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using WebKhoaHoc.Services;
using System.Net.Mime;
using System.IO;

namespace WebKhoaHoc.Controllers
{
    [Authorize]
    public class HocTapController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IFacebookPagePostService _facebookPagePostService;
        private readonly IChungChiService _chungChiService;
        private readonly IWebHostEnvironment _hostEnvironment;

        public HocTapController(
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            IFacebookPagePostService facebookPagePostService,
            IChungChiService chungChiService,
            IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _userManager = userManager;
            _facebookPagePostService = facebookPagePostService;
            _chungChiService = chungChiService;
            _hostEnvironment = hostEnvironment;
        }

        // GET: /HocTap/Index/5 (5 là KhoaHocId)
        public async Task<IActionResult> Index(int id, int? baiHocId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            // 1. Lấy thông tin khóa học, chương, bài học VÀ TÀI LIỆU ĐÍNH KÈM
            var khoaHoc = _context.KhoaHocs
                .Include(k => k.GiangVien)
                .Include(k => k.ChuongHocs)
                    .ThenInclude(c => c.BaiHocs)
                        .ThenInclude(b => b.TaiLieus)
                .FirstOrDefault(k => k.Id == id);

            if (khoaHoc == null) return NotFound();

            // 2. Lấy danh sách tất cả bài học
            var allBaiHocs = khoaHoc.ChuongHocs
                .OrderBy(c => c.ThuTu)
                .SelectMany(c => c.BaiHocs.OrderBy(b => b.ThuTu))
                .ToList();

            // 3. Xác định bài học đang xem (nếu không chọn thì lấy bài đầu tiên)
            BaiHoc currentBaiHoc = null;
            if (baiHocId.HasValue)
            {
                currentBaiHoc = allBaiHocs.FirstOrDefault(b => b.Id == baiHocId.Value);
            }
            if (currentBaiHoc == null && allBaiHocs.Any())
            {
                currentBaiHoc = allBaiHocs.First();
            }

            // 4. KIỂM TRA QUYỀN TRUY CẬP
            var dangKy = _context.DangKyKhoaHocs.FirstOrDefault(d => d.UserId == user.Id && d.KhoaHocId == id);
            bool daMua = dangKy != null;

            // Nếu CHƯA MUA VÀ bài đang xem KHÔNG PHẢI là bài học thử -> Đuổi về trang chi tiết
            if (!daMua && (currentBaiHoc == null || !currentBaiHoc.HocThu || currentBaiHoc.Id != allBaiHocs.FirstOrDefault()?.Id))
            {
                TempData["Error"] = "Bạn chưa sở hữu khóa học này! Vui lòng đăng ký mua để xem toàn bộ bài học.";
                return RedirectToAction("ChiTiet", "KhoaHoc", new { id = id });
            }

            // 5. LƯU BÀI HỌC CUỐI CÙNG (Nếu đã mua khóa học)
            if (daMua && currentBaiHoc != null)
            {
                dangKy.BaiHocCuoiCungId = currentBaiHoc.Id;
                dangKy.LastActivityAt = DateTime.Now;
                _context.Update(dangKy);
                await _context.ThongBaos
                    .Where(notification =>
                        notification.UserId == user.Id &&
                        notification.Loai == LoaiThongBao.NhacHocTap &&
                        notification.DoiTuongId == id &&
                        notification.NgayDoc == null)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(notification => notification.NgayDoc, DateTime.Now));
                await _context.SaveChangesAsync();
            }

            // 6. Lấy danh sách các bài đã học xong và tính % tiến độ
            var daHocXong = _context.TienDoHocs
                .Where(t => t.UserId == user.Id && t.DaHoanThanh == true)
                .Select(t => t.BaiHocId)
                .ToList();

            var baiDauTienChuaHoanThanh = allBaiHocs
                .FirstOrDefault(b => !daHocXong.Contains(b.Id));

            // Người học phải hoàn thành lần lượt từng bài, không thể mở bài phía sau.
            if (daMua && currentBaiHoc != null && baiDauTienChuaHoanThanh != null
                && allBaiHocs.IndexOf(currentBaiHoc) > allBaiHocs.IndexOf(baiDauTienChuaHoanThanh))
            {
                TempData["Error"] = $"Hãy hoàn thành bài \"{baiDauTienChuaHoanThanh.TieuDe}\" trước.";
                return RedirectToAction("Index", new { id, baiHocId = baiDauTienChuaHoanThanh.Id });
            }

            int tongSoBai = allBaiHocs.Count;
            int soBaiDaHoc = daHocXong.Count(bId => allBaiHocs.Any(b => b.Id == bId));
            int phanTram = tongSoBai > 0 ? (soBaiDaHoc * 100 / tongSoBai) : 0;

            ViewBag.KhoaHoc = khoaHoc;
            ViewBag.CurrentBaiHoc = currentBaiHoc;
            ViewBag.DaHocXong = daHocXong;
            ViewBag.TatCaBaiHoc = allBaiHocs;
            ViewBag.DaMua = daMua;
            ViewBag.PhanTram = phanTram;
            ViewBag.BaiDauTienChuaHoanThanh = baiDauTienChuaHoanThanh;

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Video(int baiHocId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var baiHoc = await _context.BaiHocs
                .Include(b => b.ChuongHoc)
                .FirstOrDefaultAsync(b => b.Id == baiHocId);
            if (baiHoc == null || string.IsNullOrWhiteSpace(baiHoc.VideoUrl))
                return NotFound();

            var khoaHocId = baiHoc.ChuongHoc.KhoaHocId;
            var daMua = User.IsInRole("Admin") || await _context.DangKyKhoaHocs
                .AnyAsync(d => d.UserId == user.Id && d.KhoaHocId == khoaHocId);
            var baiDauTienId = await _context.BaiHocs
                .Where(b => b.ChuongHoc.KhoaHocId == khoaHocId)
                .OrderBy(b => b.ChuongHoc.ThuTu)
                .ThenBy(b => b.ThuTu)
                .Select(b => (int?)b.Id)
                .FirstOrDefaultAsync();
            var duocHocThu = baiHoc.HocThu && baiDauTienId == baiHoc.Id;

            if (!daMua && !duocHocThu)
                return Forbid();

            string? filePath = null;
            if (baiHoc.VideoUrl.StartsWith("/protected-videos/", StringComparison.OrdinalIgnoreCase))
            {
                filePath = Path.Combine(
                    _hostEnvironment.ContentRootPath,
                    "App_Data", "khoahoc", "videos", Path.GetFileName(baiHoc.VideoUrl));
            }
            else if (baiHoc.VideoUrl.StartsWith("/uploads/khoahoc/videos/", StringComparison.OrdinalIgnoreCase))
            {
                filePath = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "khoahoc", "videos", Path.GetFileName(baiHoc.VideoUrl));
            }

            if (filePath == null || !System.IO.File.Exists(filePath))
                return NotFound();

            var contentType = Path.GetExtension(filePath).ToLowerInvariant() switch
            {
                ".webm" => "video/webm",
                ".ogv" => "video/ogg",
                _ => "video/mp4"
            };
            Response.Headers.CacheControl = "private, no-store";
            Response.Headers.Pragma = "no-cache";
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers["Content-Disposition"] = "inline";
            return PhysicalFile(filePath, contentType, enableRangeProcessing: true);
        }

        // POST: Đánh dấu đã học xong
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HoanThanhBaiHoc(int baiHocId, int khoaHocId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            // Chặn người dùng chưa mua không cho đánh dấu
            var daMua = _context.DangKyKhoaHocs.Any(d => d.UserId == user.Id && d.KhoaHocId == khoaHocId);
            if (!daMua)
            {
                TempData["Error"] = "Bạn cần mua khóa học để lưu tiến độ!";
                return RedirectToAction("Index", new { id = khoaHocId, baiHocId = baiHocId });
            }

            var khoaHoc = await _context.KhoaHocs
                .Include(k => k.GiangVien)
                .Include(k => k.ChuongHocs)
                    .ThenInclude(c => c.BaiHocs)
                .FirstOrDefaultAsync(k => k.Id == khoaHocId);
            var allBai = khoaHoc?.ChuongHocs
                .OrderBy(c => c.ThuTu)
                .SelectMany(c => c.BaiHocs.OrderBy(b => b.ThuTu))
                .ToList();

            if (allBai == null || allBai.All(b => b.Id != baiHocId))
            {
                return NotFound();
            }

            var baiDauTienChuaHoanThanh = allBai.FirstOrDefault(b =>
                !_context.TienDoHocs.Any(t => t.UserId == user.Id && t.BaiHocId == b.Id && t.DaHoanThanh));
            if (baiDauTienChuaHoanThanh != null && baiDauTienChuaHoanThanh.Id != baiHocId)
            {
                TempData["Error"] = $"Hãy hoàn thành bài \"{baiDauTienChuaHoanThanh.TieuDe}\" trước.";
                return RedirectToAction("Index", new { id = khoaHocId, baiHocId = baiDauTienChuaHoanThanh.Id });
            }

            var tienDo = _context.TienDoHocs
                .FirstOrDefault(t => t.UserId == user.Id && t.BaiHocId == baiHocId);

            if (tienDo == null)
            {
                _context.TienDoHocs.Add(new TienDoHoc
                {
                    UserId = user.Id,
                    BaiHocId = baiHocId,
                    DaHoanThanh = true,
                    NgayHoanThanh = DateTime.Now
                });
            }
            else
            {
                tienDo.DaHoanThanh = true;
                tienDo.NgayHoanThanh = DateTime.Now;
                _context.Update(tienDo);
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã đánh dấu hoàn thành bài học!";

            // Kiểm tra xem đã hoàn thành toàn bộ khóa học chưa để cấp chứng nhận (T144)
            if (allBai.Count > 0)
            {
                var lessonIds = allBai.Select(lesson => lesson.Id).ToArray();
                var completedLessonIds = await _context.TienDoHocs
                    .Where(progress => progress.UserId == user.Id &&
                        progress.DaHoanThanh &&
                        lessonIds.Contains(progress.BaiHocId))
                    .Select(progress => progress.BaiHocId)
                    .Distinct()
                    .CountAsync();

                if (completedLessonIds == allBai.Count)
                {
                    var chungChi = await _chungChiService.CapChungChiAsync(user.Id, khoaHocId);
                    if (chungChi != null)
                    {
                        TempData["Success"] = "Chúc mừng bạn đã hoàn thành 100% khóa học và nhận được Chứng nhận!";
                        TempData["ChungChiUrl"] = Url.Action("Index", "ChungChi", new { khoaHocId = khoaHocId });
                    }
                    else
                    {
                        await _facebookPagePostService.QueueGraduationPostAsync(khoaHoc!, user.Id);
                    }
                }
            }

            // Tự động tìm bài tiếp theo để chuyển
            var baiTiepTheo = allBai.SkipWhile(b => b.Id != baiHocId).Skip(1).FirstOrDefault();

            if (baiTiepTheo != null)
            {
                return RedirectToAction("Index", new { id = khoaHocId, baiHocId = baiTiepTheo.Id });
            }

            return RedirectToAction("Index", new { id = khoaHocId, baiHocId = baiHocId });
        }

        // GET: Hàm xử lý nút "Tiếp tục học" từ trang Khóa học của tôi
        public async Task<IActionResult> TiepTucHoc(int khoaHocId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            var dangKy = _context.DangKyKhoaHocs.FirstOrDefault(d => d.UserId == user.Id && d.KhoaHocId == khoaHocId);
            if (dangKy == null) return RedirectToAction("KhoaHocCuaToi", "Profile");

            // Nếu đã có bài học cuối cùng thì vào bài đó, nếu chưa thì vào bài đầu tiên
            if (dangKy.BaiHocCuoiCungId.HasValue)
            {
                return RedirectToAction("Index", new { id = khoaHocId, baiHocId = dangKy.BaiHocCuoiCungId.Value });
            }

            return RedirectToAction("Index", new { id = khoaHocId });
        }
    }
}