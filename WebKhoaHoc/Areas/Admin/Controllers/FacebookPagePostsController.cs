using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Helpers;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.ViewModels;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class FacebookPagePostsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IFacebookPagePostService _facebookPagePostService;
        private readonly IGraduationImageComposer _graduationImageComposer;
        private readonly ILogger<FacebookPagePostsController> _logger;

        public FacebookPagePostsController(
            AppDbContext context,
            IFacebookPagePostService facebookPagePostService,
            IGraduationImageComposer graduationImageComposer,
            ILogger<FacebookPagePostsController> logger)
        {
            _context = context;
            _facebookPagePostService = facebookPagePostService;
            _graduationImageComposer = graduationImageComposer;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var posts = await _context.FacebookPagePosts
                .OrderBy(post => post.Status == FacebookPagePostStatus.PendingReview ? 0 : 1)
                .ThenByDescending(post => post.CreatedAt)
                .ToListAsync();

            return View(posts);
        }

        public IActionResult Create() => View(new FacebookPagePostInputModel());

        public async Task<IActionResult> Edit(int id)
        {
            var post = await _context.FacebookPagePosts
                .FirstOrDefaultAsync(item =>
                    item.Id == id && item.Status == FacebookPagePostStatus.PendingReview);
            if (post == null)
            {
                return NotFound();
            }

            return View(new FacebookPagePostInputModel { Id = post.Id, Message = post.Message });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(FacebookPagePostInputModel model)
        {
            model.Message = model.Message?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(model.Message))
            {
                ModelState.AddModelError(nameof(model.Message), "Vui lòng nhập nội dung bài đăng.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            _context.FacebookPagePosts.Add(new FacebookPagePost
            {
                EventKey = Guid.NewGuid().ToString("N"),
                Type = FacebookPagePostType.Manual,
                Status = FacebookPagePostStatus.PendingReview,
                Message = model.Message,
                CreatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            });

            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã tạo bài viết nháp để duyệt.";
            return this.RedirectOrJson(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, FacebookPagePostInputModel model)
        {
            model.Message = model.Message?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(model.Message))
            {
                ModelState.AddModelError(nameof(model.Message), "Vui lòng nhập nội dung bài đăng.");
            }

            if (!ModelState.IsValid)
            {
                model.Id = id;
                return View(model);
            }

            var updated = await _context.FacebookPagePosts
                .Where(item => item.Id == id && item.Status == FacebookPagePostStatus.PendingReview)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.Message, model.Message)
                    .SetProperty(item => item.LastError, (string?)null));
            if (updated == 0)
            {
                return this.ErrorOrRedirect(
                    "Bản nháp không còn chờ duyệt nên không thể sửa.",
                    nameof(Index),
                    statusCode: StatusCodes.Status409Conflict);
            }

            TempData["Success"] = "Đã cập nhật bản nháp.";
            return this.RedirectOrJson(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Publish(int id)
        {
            var post = await _context.FacebookPagePosts
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == id);
            if (post == null)
            {
                return this.ErrorOrRedirect(
                    "Không tìm thấy bài đăng.",
                    nameof(Index),
                    statusCode: StatusCodes.Status404NotFound);
            }

            var claimed = await _context.FacebookPagePosts
                .Where(item => item.Id == id && item.Status == FacebookPagePostStatus.PendingReview)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.Status, FacebookPagePostStatus.Publishing)
                    .SetProperty(item => item.PublishingStartedAt, DateTime.Now)
                    .SetProperty(item => item.LastError, (string?)null));
            if (claimed == 0)
            {
                return this.ErrorOrRedirect(
                    "Bài viết này không còn ở trạng thái chờ duyệt.",
                    nameof(Index),
                    statusCode: StatusCodes.Status409Conflict);
            }

            try
            {
                var facebookPostId = await _facebookPagePostService.PublishAsync(post);
                await _context.FacebookPagePosts
                    .Where(item => item.Id == id && item.Status == FacebookPagePostStatus.Publishing)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(item => item.Status, FacebookPagePostStatus.Published)
                        .SetProperty(item => item.FacebookPostId, facebookPostId)
                        .SetProperty(item => item.PublishedAt, DateTime.Now)
                        .SetProperty(item => item.PublishingStartedAt, (DateTime?)null)
                        .SetProperty(item => item.PublishedByUserId, User.FindFirstValue(ClaimTypes.NameIdentifier))
                        .SetProperty(item => item.StudentUserId, (string?)null)
                        .SetProperty(item => item.AnonymousMessage, (string?)null)
                        .SetProperty(item => item.ImageUrl, (string?)null));

                TempData["Success"] = "Đã đăng bài lên Facebook.";
            }
            catch (Exception exception) when (
                exception is HttpRequestException ||
                exception is InvalidOperationException ||
                exception is TaskCanceledException ||
                exception is JsonException)
            {
                _logger.LogError(exception, "Failed publishing Facebook Page post {PostId}", id);
                var error = exception.Message.Length > 2000
                    ? exception.Message[..2000]
                    : exception.Message;
                await _context.FacebookPagePosts
                    .Where(item => item.Id == id && item.Status == FacebookPagePostStatus.Publishing)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(item => item.Status, FacebookPagePostStatus.PendingReview)
                        .SetProperty(item => item.PublishingStartedAt, (DateTime?)null)
                        .SetProperty(item => item.LastError, error));

                TempData["Error"] = $"Đăng bài thất bại: {exception.Message}";
            }

            return this.RedirectOrJson(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Retry(int id)
        {
            var retried = await _context.FacebookPagePosts
                .Where(item => item.Id == id && item.Status == FacebookPagePostStatus.Failed)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.Status, FacebookPagePostStatus.PendingPublish)
                    .SetProperty(item => item.NextAttemptAt, DateTime.Now)
                    .SetProperty(item => item.PublishAttempts, 0)
                    .SetProperty(item => item.PublishingStartedAt, (DateTime?)null)
                    .SetProperty(item => item.LastError, (string?)null));
            if (retried == 0)
            {
                return this.ErrorOrRedirect(
                    "Bài viết không ở trạng thái lỗi để thử lại.",
                    nameof(Index),
                    statusCode: StatusCodes.Status409Conflict);
            }
            TempData["Success"] = "Đã đưa bài viết trở lại hàng đợi tự đăng.";

            return this.RedirectOrJson(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var post = await _context.FacebookPagePosts
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == id);
            if (post == null)
            {
                return this.ErrorOrRedirect(
                    "Không tìm thấy bài đăng.",
                    nameof(Index),
                    statusCode: StatusCodes.Status404NotFound);
            }

            if (post.Status is not (
                FacebookPagePostStatus.PendingReview or
                FacebookPagePostStatus.PendingPublish or
                FacebookPagePostStatus.Failed))
            {
                return this.ErrorOrRedirect(
                    "Chỉ có thể xóa bài đang chờ hoặc đăng thất bại.",
                    nameof(Index),
                    statusCode: StatusCodes.Status409Conflict);
            }

            var deleted = await _context.FacebookPagePosts
                .Where(item =>
                    item.Id == id &&
                    (item.Status == FacebookPagePostStatus.PendingReview ||
                     item.Status == FacebookPagePostStatus.PendingPublish ||
                     item.Status == FacebookPagePostStatus.Failed))
                .ExecuteDeleteAsync();
            if (deleted == 0)
            {
                return this.ErrorOrRedirect(
                    "Bài viết đang được xử lý hoặc đã đăng nên không thể xóa khỏi danh sách.",
                    nameof(Index),
                    statusCode: StatusCodes.Status409Conflict);
            }

            await _graduationImageComposer.DeleteAsync(post.ImageUrl);
            TempData["Success"] = "Đã xóa bài viết khỏi hàng đợi.";
            return this.RedirectOrJson(nameof(Index));
        }
    }
}
