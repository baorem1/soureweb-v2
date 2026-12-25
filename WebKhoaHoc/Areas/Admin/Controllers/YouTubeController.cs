using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebKhoaHoc.Helpers;
using WebKhoaHoc.Models.ViewModels;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    [Route("Admin/YouTube")]
    public class YouTubeController : Controller
    {
        private readonly IYouTubeAdminService _youTubeService;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<YouTubeController> _logger;

        public YouTubeController(
            IYouTubeAdminService youTubeService,
            IServiceScopeFactory scopeFactory,
            ILogger<YouTubeController> logger)
        {
            _youTubeService = youTubeService;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(
            string? videoPageToken,
            string? commentPageToken,
            CancellationToken cancellationToken)
        {
            var model = new YouTubeAdminViewModel
            {
                IsConfigured = _youTubeService.IsConfigured,
                GeminiConfigured = _youTubeService.IsGeminiConfigured
            };

            var connection = await _youTubeService.GetConnectionAsync(cancellationToken);
            if (connection != null)
            {
                model.IsConnected = true;
                model.ChannelId = connection.ChannelId;
                model.ChannelTitle = connection.ChannelTitle;
                model.AutoReplyEnabled = connection.AutoReplyEnabled;
                model.AutoRepliesToday = await _youTubeService.GetAutoRepliesTodayAsync(cancellationToken);

                var videosTask = GetVideosInScopeAsync(videoPageToken, cancellationToken);
                var commentsTask = GetCommentsInScopeAsync(commentPageToken, cancellationToken);

                try
                {
                    var videos = await videosTask;
                    model.Videos = videos.Videos.ToList();
                    model.NextVideosPageToken = videos.NextPageToken;
                }
                catch (InvalidOperationException exception)
                {
                    TempData["Error"] = exception.Message;
                }
                catch (HttpRequestException exception)
                {
                    _logger.LogError(exception, "Could not load YouTube videos.");
                    TempData["Error"] = "Không tải được danh sách video từ YouTube.";
                }
                catch (OperationCanceledException exception)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        _logger.LogInformation(exception, "Loading YouTube videos was canceled with the HTTP request.");
                    }
                    else
                    {
                        _logger.LogWarning(exception, "Loading YouTube videos timed out.");
                        TempData["Error"] = "YouTube phản hồi quá lâu khi tải danh sách video. Vui lòng tải lại trang.";
                    }
                }

                try
                {
                    var comments = await commentsTask;
                    model.Comments = comments.Comments.ToList();
                    model.NextCommentsPageToken = comments.NextPageToken;
                }
                catch (InvalidOperationException exception)
                {
                    TempData["Error"] ??= exception.Message;
                }
                catch (HttpRequestException exception)
                {
                    _logger.LogError(exception, "Could not load YouTube comments.");
                    TempData["Error"] ??= "Không tải được bình luận từ YouTube.";
                }
                catch (OperationCanceledException exception)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        _logger.LogInformation(exception, "Loading YouTube comments was canceled with the HTTP request.");
                    }
                    else
                    {
                        _logger.LogWarning(exception, "Loading YouTube comments timed out.");
                        TempData["Error"] ??= "YouTube phản hồi quá lâu khi tải bình luận. Vui lòng tải lại trang.";
                    }
                }
            }

            return View(model);
        }

        private async Task<YouTubeVideoListPage> GetVideosInScopeAsync(
            string? pageToken,
            CancellationToken cancellationToken)
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var youTubeService = scope.ServiceProvider.GetRequiredService<IYouTubeAdminService>();
            return await youTubeService.GetVideosAsync(pageToken, cancellationToken);
        }

        private async Task<YouTubeCommentListPage> GetCommentsInScopeAsync(
            string? pageToken,
            CancellationToken cancellationToken)
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var youTubeService = scope.ServiceProvider.GetRequiredService<IYouTubeAdminService>();
            return await youTubeService.GetCommentsAsync(pageToken, cancellationToken);
        }

        [HttpGet("connect")]
        public IActionResult Connect()
        {
            if (!_youTubeService.IsConfigured)
            {
                TempData["Error"] = "Chưa cấu hình OAuth YouTube trong User Secrets.";
                return RedirectToAction(nameof(Index));
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Challenge();

            return Redirect(_youTubeService.CreateAuthorizationUrl(userId));
        }

        [HttpGet("oauth-callback")]
        public async Task<IActionResult> OAuthCallback(
            string? code,
            string? state,
            string? error,
            CancellationToken cancellationToken)
        {
            if (!string.IsNullOrWhiteSpace(error))
            {
                TempData["Error"] = "Bạn chưa cấp quyền kết nối YouTube.";
                return RedirectToAction(nameof(Index));
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(state))
            {
                TempData["Error"] = "Thông tin OAuth YouTube không đầy đủ. Vui lòng kết nối lại.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                await _youTubeService.CompleteAuthorizationAsync(code, state, userId, cancellationToken);
                TempData["Success"] = "Đã kết nối kênh YouTube.";
            }
            catch (InvalidOperationException exception)
            {
                TempData["Error"] = exception.Message;
            }
            catch (HttpRequestException exception)
            {
                _logger.LogError(exception, "YouTube OAuth callback failed.");
                TempData["Error"] = "Không kết nối được với Google. Vui lòng thử lại.";
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                TempData["Error"] = "Google phản hồi quá lâu. Vui lòng thử kết nối lại.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost("disconnect")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Disconnect(CancellationToken cancellationToken)
        {
            try
            {
                await _youTubeService.DisconnectAsync(cancellationToken);
                var message = "Đã ngắt kết nối YouTube và thu hồi quyền ứng dụng.";
                if (IsAjaxRequest())
                    return Json(new { success = true, message });
                TempData["Success"] = message;
            }
            catch (InvalidOperationException exception)
            {
                if (IsAjaxRequest())
                    return BadRequest(new { message = exception.Message });
                TempData["Error"] = exception.Message;
            }
            catch (HttpRequestException exception)
            {
                _logger.LogError(exception, "YouTube disconnect failed.");
                const string message = "Không liên hệ được với Google để thu hồi quyền. Kết nối vẫn được giữ lại.";
                if (IsAjaxRequest())
                    return StatusCode(StatusCodes.Status502BadGateway, new { message });
                TempData["Error"] = message;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost("auto-reply")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetAutoReply(bool enabled, CancellationToken cancellationToken)
        {
            try
            {
                await _youTubeService.SetAutoReplyEnabledAsync(enabled, cancellationToken);
                var message = enabled
                    ? "Đã bật Gemini tự trả lời. Chỉ bình luận mới phát sinh từ thời điểm này mới được xét; giới hạn tối đa 20 phản hồi mỗi ngày."
                    : "Đã tắt Gemini tự trả lời.";
                if (IsAjaxRequest())
                    return Json(new { enabled, message });
                TempData["Success"] = message;
            }
            catch (InvalidOperationException exception)
            {
                if (IsAjaxRequest())
                    return BadRequest(new { message = exception.Message });
                TempData["Error"] = exception.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost("upload")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(UploadFileValidator.MaxVideoSize + 128 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = UploadFileValidator.MaxVideoSize + 128 * 1024)]
        public async Task<IActionResult> Upload(
            YouTubeVideoUploadViewModel model,
            IFormFile? video,
            CancellationToken cancellationToken)
        {
            model.Title = model.Title?.Trim() ?? string.Empty;
            model.Description = model.Description?.Trim() ?? string.Empty;
            if (!ModelState.IsValid)
            {
                const string message = "Kiểm tra lại tiêu đề, mô tả và chế độ hiển thị video.";
                if (IsAjaxRequest())
                    return BadRequest(new { message });
                TempData["Error"] = message;
                return RedirectToAction(nameof(Index));
            }

            if (video == null)
            {
                const string message = "Vui lòng chọn tệp video.";
                if (IsAjaxRequest())
                    return BadRequest(new { message });
                TempData["Error"] = message;
                return RedirectToAction(nameof(Index));
            }

            var validation = await UploadFileValidator.ValidateVideoAsync(video);
            if (!validation.IsValid)
            {
                if (IsAjaxRequest())
                    return BadRequest(new { message = validation.Error });
                TempData["Error"] = validation.Error;
                return RedirectToAction(nameof(Index));
            }

            try
            {
                await using var stream = video.OpenReadStream();
                var videoId = await _youTubeService.UploadVideoAsync(
                    model.Title,
                    model.Description,
                    model.PrivacyStatus,
                    stream,
                    video.Length,
                    validation.ContentType!,
                    cancellationToken);
                var message = $"Đã tải video lên YouTube ở chế độ {model.PrivacyStatus}.";
                if (IsAjaxRequest())
                    return Json(new
                    {
                        message,
                        videoId,
                        title = model.Title,
                        privacyStatus = model.PrivacyStatus
                    });
                TempData["Success"] = message;
                TempData["UploadedVideoId"] = videoId;
            }
            catch (InvalidOperationException exception)
            {
                if (IsAjaxRequest())
                    return BadRequest(new { message = exception.Message });
                TempData["Error"] = exception.Message;
            }
            catch (HttpRequestException exception)
            {
                _logger.LogError(exception, "YouTube video upload failed.");
                const string message = "Không kết nối được với YouTube để tải video lên.";
                if (IsAjaxRequest())
                    return StatusCode(StatusCodes.Status502BadGateway, new { message });
                TempData["Error"] = message;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                const string message = "Tải video lên quá thời gian chờ. Hãy thử lại với mạng ổn định hơn.";
                if (IsAjaxRequest())
                    return StatusCode(StatusCodes.Status504GatewayTimeout, new { message });
                TempData["Error"] = message;
            }

            return RedirectToAction(nameof(Index));
        }

        private bool IsAjaxRequest() =>
            string.Equals(
                Request.Headers["X-Requested-With"],
                "XMLHttpRequest",
                StringComparison.OrdinalIgnoreCase);

    }
}
