using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;

namespace WebKhoaHoc.Controllers
{
    [Authorize]
    public class HocTapController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public HocTapController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /HocTap/Index/5 (5 là KhoaHocId)
        public async Task<IActionResult> Index(int id, int? baiHocId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            // 1. Kiểm tra xem user đã mua khóa học này chưa
            var daMua = _context.DangKyKhoaHocs.Any(d => d.UserId == user.Id && d.KhoaHocId == id);
            if (!daMua)
            {
                TempData["Error"] = "Bạn chưa sở hữu khóa học này!";
                return RedirectToAction("KhoaHocCuaToi", "Profile");
            }

            // 2. Lấy thông tin khóa học, chương, bài học VÀ TÀI LIỆU ĐÍNH KÈM
            var khoaHoc = _context.KhoaHocs
                .Include(k => k.ChuongHocs)
                    .ThenInclude(c => c.BaiHocs)
                        .ThenInclude(b => b.TaiLieus) // BẮT BUỘC PHẢI CÓ DÒNG NÀY ĐỂ LẤY TÀI LIỆU
                .FirstOrDefault(k => k.Id == id);

            if (khoaHoc == null) return NotFound();

            // 3. Xác định bài học đang xem (nếu không chọn thì lấy bài đầu tiên)
            var allBaiHocs = khoaHoc.ChuongHocs.SelectMany(c => c.BaiHocs).OrderBy(b => b.ThuTu).ToList();

            BaiHoc currentBaiHoc = null;
            if (baiHocId.HasValue)
            {
                currentBaiHoc = allBaiHocs.FirstOrDefault(b => b.Id == baiHocId.Value);
            }

            if (currentBaiHoc == null && allBaiHocs.Any())
            {
                currentBaiHoc = allBaiHocs.First();
            }

            // 4. Lấy danh sách các bài đã học xong của user này trong khóa này
            var daHocXong = _context.TienDoHocs
                .Where(t => t.UserId == user.Id && t.DaHoanThanh == true)
                .Select(t => t.BaiHocId)
                .ToList();

            ViewBag.KhoaHoc = khoaHoc;
            ViewBag.CurrentBaiHoc = currentBaiHoc;
            ViewBag.DaHocXong = daHocXong;
            ViewBag.TatCaBaiHoc = allBaiHocs;

            return View();
        }

        // POST: Đánh dấu đã học xong
        [HttpPost]
        public async Task<IActionResult> HoanThanhBaiHoc(int baiHocId, int khoaHocId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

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

            // Load lại trang học tập
            return RedirectToAction("Index", new { id = khoaHocId, baiHocId = baiHocId });
        }
    }
}