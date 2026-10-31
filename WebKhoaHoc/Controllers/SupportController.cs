using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.ViewModels;

namespace WebKhoaHoc.Controllers
{
    [Route("Support")]
    public class SupportController : Controller
    {
        private readonly AppDbContext _context;

        public SupportController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost("send")]
        public async Task<IActionResult> Send([FromBody] SupportMessageRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Message))
                return BadRequest(new { message = "Nội dung tin nhắn không được để trống." });

            var conversation = await GetOrCreateConversation(request.ConversationId);
            if (conversation == null) return NotFound();

            _context.TinNhans.Add(new TinNhan
            {
                HoiThoaiId = conversation.Id,
                VaiTro = VaiTroTinNhan.KhachHang,
                NoiDung = request.Message.Trim(),
                DaGui = true,
                ThoiGian = DateTime.Now
            });
            conversation.ThoiGianCapNhat = DateTime.Now;
            await _context.SaveChangesAsync();

            return Ok(new { conversationId = conversation.Id });
        }

        [HttpPost("handoff")]
        public async Task<IActionResult> Handoff([FromBody] SupportMessageRequest request)
        {
            var conversation = await GetOrCreateConversation(request.ConversationId);
            if (conversation == null) return NotFound();

            conversation.AIDangBat = false;
            conversation.TrangThai = TrangThaiHoiThoai.CanNhanVien;
            conversation.ThoiGianCapNhat = DateTime.Now;

            if (!string.IsNullOrWhiteSpace(request.Message))
            {
                _context.TinNhans.Add(new TinNhan
                {
                    HoiThoaiId = conversation.Id,
                    VaiTro = VaiTroTinNhan.KhachHang,
                    NoiDung = request.Message.Trim(),
                    DaGui = true,
                    ThoiGian = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
            return Ok(new { conversationId = conversation.Id, status = conversation.TrangThai.ToString() });
        }

        [HttpGet("messages/{id:int}")]
        public async Task<IActionResult> Messages(int id)
        {
            var messages = await _context.TinNhans
                .Where(m => m.HoiThoaiId == id)
                .OrderBy(m => m.Id)
                .Select(m => new
                {
                    m.Id,
                    Role = m.VaiTro,
                    m.NoiDung,
                    m.ThoiGian
                })
                .ToListAsync();

            return Ok(messages);
        }

        private async Task<HoiThoai?> GetOrCreateConversation(int? conversationId)
        {
            var userId = User.Identity?.IsAuthenticated == true ? User.FindFirstValue(ClaimTypes.NameIdentifier) : null;
            var key = userId ?? $"web-{HttpContext.Session.Id}";

            if (conversationId.HasValue)
            {
                return await _context.HoiThoais.FirstOrDefaultAsync(h =>
                    h.Id == conversationId.Value &&
                    (h.UserId == userId || (userId == null && h.MaKhachNenTang == key)));
            }

            var conversation = await _context.HoiThoais
                .Where(h => h.MaKhachNenTang == key && h.TrangThai != TrangThaiHoiThoai.DaDong)
                .OrderByDescending(h => h.ThoiGianCapNhat)
                .FirstOrDefaultAsync();

            if (conversation != null) return conversation;

            conversation = new HoiThoai
            {
                Kenh = KenhChat.Web,
                MaKhachNenTang = key,
                TenKhach = User.Identity?.IsAuthenticated == true ? User.FindFirst("HoTen")?.Value ?? User.Identity.Name : "Khách web",
                UserId = userId,
                AIDangBat = true,
                TrangThai = TrangThaiHoiThoai.DangMo,
                ThoiGianTao = DateTime.Now,
                ThoiGianCapNhat = DateTime.Now
            };
            _context.HoiThoais.Add(conversation);
            await _context.SaveChangesAsync();
            return conversation;
        }
    }
}
