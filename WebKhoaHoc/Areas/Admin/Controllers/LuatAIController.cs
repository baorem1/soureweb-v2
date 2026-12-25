using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebKhoaHoc.Helpers;
using WebKhoaHoc.Models;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class LuatAIController : Controller
    {
        private readonly ILuatAIService _service;

        public LuatAIController(ILuatAIService service)
        {
            _service = service;
        }

        public async Task<IActionResult> Index() => View(await _service.GetAllAsync());

        public IActionResult Create() => View("Edit", new LuatAI
        {
            KichHoat = true,
            PhamVi = LuatAIPhamVi.Chatbox
        });

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LuatAI model)
        {
            if (!ModelState.IsValid) return View("Edit", model);
            await _service.CreateAsync(model, User.FindFirstValue(ClaimTypes.NameIdentifier));
            TempData["Success"] = "Đã tạo luật AI.";
            return this.RedirectOrJson(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var rule = await _service.GetAsync(id);
            if (rule != null)
                ViewBag.IsLegacyScope = LuatAIPhamVi.IsLegacyShared(rule.PhamVi);
            return rule == null ? NotFound() : View(rule);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(LuatAI model)
        {
            if (!ModelState.IsValid) return View(model);
            if (!await _service.UpdateAsync(model, User.FindFirstValue(ClaimTypes.NameIdentifier)))
                return this.ErrorOrRedirect(
                    "Không tìm thấy luật AI để cập nhật.",
                    nameof(Index),
                    statusCode: StatusCodes.Status404NotFound);
            TempData["Success"] = "Đã cập nhật luật AI.";
            return this.RedirectOrJson(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id)
        {
            if (!await _service.ToggleAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)))
                return this.ErrorOrRedirect(
                    "Không tìm thấy luật AI.",
                    nameof(Index),
                    statusCode: StatusCodes.Status404NotFound);
            TempData["Success"] = "Đã cập nhật trạng thái luật AI.";
            return this.RedirectOrJson(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Move(int id, int direction, CancellationToken cancellationToken)
        {
            if (!await _service.MoveAsync(
                    id,
                    direction,
                    User.FindFirstValue(ClaimTypes.NameIdentifier),
                    cancellationToken))
                return this.ErrorOrRedirect(
                    "Không thể đổi thứ tự luật ở vị trí này.",
                    nameof(Index),
                    statusCode: StatusCodes.Status409Conflict);
            TempData["Success"] = "Đã cập nhật thứ tự luật AI.";
            return this.RedirectOrJson(nameof(Index));
        }

        public async Task<IActionResult> History(int id)
        {
            var rule = await _service.GetAsync(id);
            if (rule == null) return NotFound();
            ViewBag.Rule = rule;
            return View(await _service.GetHistoryAsync(id));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id, int historyId)
        {
            if (!await _service.RestoreAsync(id, historyId, User.FindFirstValue(ClaimTypes.NameIdentifier)))
                return this.ErrorOrRedirect(
                    "Không tìm thấy phiên bản luật AI cần khôi phục.",
                    nameof(History),
                    new { id },
                    StatusCodes.Status404NotFound);
            TempData["Success"] = "Đã khôi phục phiên bản luật AI.";
            return this.RedirectOrJson(nameof(History), new { id });
        }

        public async Task<IActionResult> PreviewPrompt(
            string scope = LuatAIPhamVi.Chatbox,
            CancellationToken cancellationToken = default)
        {
            if (!LuatAIPhamVi.IsBotScope(scope))
                return BadRequest();

            ViewBag.Scope = scope;
            ViewBag.ScopeName = LuatAIPhamVi.GetDisplayName(scope);
            ViewBag.Prompt = await _service.BuildPromptRulesAsync(scope, cancellationToken);
            return View();
        }
    }
}
