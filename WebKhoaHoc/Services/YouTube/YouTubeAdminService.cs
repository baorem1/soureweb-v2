using System.Net;
using System.Net.Http.Headers;
using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.ViewModels;

namespace WebKhoaHoc.Services
{
    public sealed class YouTubeOAuthOptions
    {
        public const string SectionName = "YouTubeOAuth";

        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
        public string RedirectUri { get; set; } = string.Empty;
    }

    public class YouTubeAdminService : IYouTubeAdminService
    {
        private const string UploadScope = "https://www.googleapis.com/auth/youtube.upload";
        private const string ManageScope = "https://www.googleapis.com/auth/youtube.force-ssl";
        private const string TokenEndpoint = "https://oauth2.googleapis.com/token";
        private const string RevokeEndpoint = "https://oauth2.googleapis.com/revoke";
        private const string ApiBaseUrl = "https://www.googleapis.com/youtube/v3/";
        private const string UploadBaseUrl = "https://www.googleapis.com/upload/youtube/v3/videos";
        private const int ConnectionId = 1;
        public const int DailyAutoReplyLimit = 20;
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly AppDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IDataProtector _tokenProtector;
        private readonly IDataProtector _stateProtector;
        private readonly IYouTubeGeminiReplyService _geminiReplyService;
        private readonly ILuatAIService _luatAIService;
        private readonly YouTubeOAuthOptions _options;
        private readonly ILogger<YouTubeAdminService> _logger;

        public YouTubeAdminService(
            AppDbContext context,
            IHttpClientFactory httpClientFactory,
            IDataProtectionProvider dataProtectionProvider,
            IYouTubeGeminiReplyService geminiReplyService,
            ILuatAIService luatAIService,
            IOptions<YouTubeOAuthOptions> options,
            ILogger<YouTubeAdminService> logger)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
            _tokenProtector = dataProtectionProvider.CreateProtector("WebKhoaHoc.YouTube.RefreshToken.v1");
            _stateProtector = dataProtectionProvider.CreateProtector("WebKhoaHoc.YouTube.OAuthState.v1");
            _geminiReplyService = geminiReplyService;
            _luatAIService = luatAIService;
            _options = options.Value;
            _logger = logger;
        }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_options.ClientId) &&
            !string.IsNullOrWhiteSpace(_options.ClientSecret) &&
            Uri.TryCreate(_options.RedirectUri, UriKind.Absolute, out var redirectUri) &&
            redirectUri.Scheme == Uri.UriSchemeHttps;

        public bool IsGeminiConfigured => _geminiReplyService.IsConfigured;

        public async Task<YouTubeConnectionSummary?> GetConnectionAsync(CancellationToken cancellationToken = default)
        {
            var connection = await _context.YouTubeChannelConnections
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == ConnectionId, cancellationToken);

            return connection == null
                ? null
                : new YouTubeConnectionSummary(
                    connection.ChannelId,
                    connection.ChannelTitle,
                    connection.AutoReplyEnabled,
                    connection.AutoReplyStartedAtUtc);
        }

        public string CreateAuthorizationUrl(string userId)
        {
            EnsureConfigured();

            var state = new OAuthState(
                userId,
                Guid.NewGuid().ToString("N"),
                DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds());
            var protectedState = WebEncoders.Base64UrlEncode(
                _stateProtector.Protect(JsonSerializer.SerializeToUtf8Bytes(state, JsonOptions)));
            var query = new Dictionary<string, string?>
            {
                ["client_id"] = _options.ClientId,
                ["redirect_uri"] = _options.RedirectUri,
                ["response_type"] = "code",
                ["scope"] = $"{UploadScope} {ManageScope}",
                ["access_type"] = "offline",
                ["prompt"] = "consent",
                ["include_granted_scopes"] = "true",
                ["state"] = protectedState
            };

            return QueryHelpers.AddQueryString("https://accounts.google.com/o/oauth2/v2/auth", query);
        }

        public async Task CompleteAuthorizationAsync(
            string code,
            string state,
            string userId,
            CancellationToken cancellationToken = default)
        {
            EnsureConfigured();

            OAuthState parsedState;
            try
            {
                var protectedBytes = WebEncoders.Base64UrlDecode(state);
                var stateBytes = _stateProtector.Unprotect(protectedBytes);
                parsedState = JsonSerializer.Deserialize<OAuthState>(stateBytes, JsonOptions)
                    ?? throw new InvalidOperationException("Trạng thái OAuth không hợp lệ.");
            }
            catch (CryptographicException exception)
            {
                throw new InvalidOperationException("Trạng thái OAuth không hợp lệ hoặc đã hết hạn.", exception);
            }
            catch (FormatException exception)
            {
                throw new InvalidOperationException("Trạng thái OAuth không hợp lệ.", exception);
            }
            catch (JsonException exception)
            {
                throw new InvalidOperationException("Không đọc được trạng thái OAuth.", exception);
            }

            if (parsedState.ExpiresAtUnix < DateTimeOffset.UtcNow.ToUnixTimeSeconds() ||
                !string.Equals(parsedState.UserId, userId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Phiên kết nối YouTube đã hết hạn. Vui lòng thử kết nối lại.");
            }

            var token = await ExchangeAuthorizationCodeAsync(code, cancellationToken);
            var refreshToken = token.RefreshToken;
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                throw new InvalidOperationException(
                    "Google không cấp refresh token. Hãy gỡ quyền ứng dụng SpaceX trong tài khoản Google rồi kết nối lại.");
            }

            var channel = await GetAuthorizedChannelAsync(token.AccessToken, cancellationToken);
            var existing = await _context.YouTubeChannelConnections
                .FirstOrDefaultAsync(item => item.Id == ConnectionId, cancellationToken);
            var now = DateTime.UtcNow;
            if (existing == null)
            {
                existing = new YouTubeChannelConnection
                {
                    Id = ConnectionId,
                    ChannelId = channel.Id,
                    ChannelTitle = channel.Snippet.Title,
                    UploadsPlaylistId = channel.ContentDetails.RelatedPlaylists.Uploads,
                    EncryptedRefreshToken = _tokenProtector.Protect(refreshToken),
                    ConnectedAt = now,
                    UpdatedAt = now
                };
                _context.YouTubeChannelConnections.Add(existing);
            }
            else
            {
                if (!string.Equals(existing.ChannelId, channel.Id, StringComparison.Ordinal))
                {
                    existing.AutoReplyEnabled = false;
                    existing.AutoReplyStartedAtUtc = null;
                }
                existing.ChannelId = channel.Id;
                existing.ChannelTitle = channel.Snippet.Title;
                existing.UploadsPlaylistId = channel.ContentDetails.RelatedPlaylists.Uploads;
                existing.EncryptedRefreshToken = _tokenProtector.Protect(refreshToken);
                existing.UpdatedAt = now;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task DisconnectAsync(CancellationToken cancellationToken = default)
        {
            var connection = await _context.YouTubeChannelConnections
                .FirstOrDefaultAsync(item => item.Id == ConnectionId, cancellationToken);
            if (connection == null) return;

            EnsureConfigured();
            var refreshToken = UnprotectRefreshToken(connection.EncryptedRefreshToken);
            using var request = new HttpRequestMessage(HttpMethod.Post, RevokeEndpoint)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["token"] = refreshToken
                })
            };
            using var response = await CreateHttpClient().SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.BadRequest)
            {
                throw new InvalidOperationException(
                    $"Google chưa thu hồi được quyền YouTube ({(int)response.StatusCode}). Vui lòng thử lại.");
            }

            _context.YouTubeChannelConnections.Remove(connection);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<string> UploadVideoAsync(
            string title,
            string description,
            string privacyStatus,
            Stream videoStream,
            long videoLength,
            string contentType,
            CancellationToken cancellationToken = default)
        {
            var accessToken = await GetAccessTokenAsync(cancellationToken);
            var metadata = JsonSerializer.Serialize(new
            {
                snippet = new { title, description },
                status = new { privacyStatus }
            }, JsonOptions);

            using var initiateRequest = new HttpRequestMessage(
                HttpMethod.Post,
                $"{UploadBaseUrl}?uploadType=resumable&part=snippet,status");
            initiateRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            initiateRequest.Headers.Add(
                "X-Upload-Content-Length",
                videoLength.ToString(CultureInfo.InvariantCulture));
            initiateRequest.Headers.Add("X-Upload-Content-Type", contentType);
            initiateRequest.Content = new StringContent(metadata, Encoding.UTF8, "application/json");

            using var initiateResponse = await CreateHttpClient()
                .SendAsync(initiateRequest, cancellationToken);
            await EnsureSuccessAsync(initiateResponse, "Không tạo được phiên tải video lên YouTube.", cancellationToken);
            var uploadUri = initiateResponse.Headers.Location;
            if (uploadUri == null || !uploadUri.IsAbsoluteUri)
                throw new InvalidOperationException("YouTube không trả về địa chỉ tải video.");

            using var uploadRequest = new HttpRequestMessage(HttpMethod.Put, uploadUri);
            uploadRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            var streamContent = new StreamContent(videoStream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            streamContent.Headers.ContentLength = videoLength;
            uploadRequest.Content = streamContent;

            using var uploadResponse = await CreateHttpClient()
                .SendAsync(uploadRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            var uploadResult = await ReadJsonAsync<VideoUploadResponse>(
                uploadResponse,
                "Không tải được video lên YouTube.",
                cancellationToken);
            return uploadResult.Id;
        }

        public async Task SetAutoReplyEnabledAsync(bool enabled, CancellationToken cancellationToken = default)
        {
            var connection = await _context.YouTubeChannelConnections
                .FirstOrDefaultAsync(item => item.Id == ConnectionId, cancellationToken)
                ?? throw new InvalidOperationException("Chưa kết nối kênh YouTube.");
            if (enabled && !_geminiReplyService.IsConfigured)
                throw new InvalidOperationException("Cần cấu hình Gemini:ApiKey trước khi bật tự trả lời.");

            connection.AutoReplyEnabled = enabled;
            connection.AutoReplyStartedAtUtc = enabled ? DateTime.UtcNow : null;
            connection.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }

        public Task<int> GetAutoRepliesTodayAsync(CancellationToken cancellationToken = default)
        {
            var dayStartUtc = DateTime.UtcNow.Date;
            var nextDayStartUtc = dayStartUtc.AddDays(1);
            return _context.YouTubeAutoReplyLogs.CountAsync(
                log => log.AttemptedAtUtc >= dayStartUtc && log.AttemptedAtUtc < nextDayStartUtc,
                cancellationToken);
        }

        public async Task<YouTubeVideoListPage> GetVideosAsync(
            string? pageToken,
            CancellationToken cancellationToken = default)
        {
            var connection = await GetConnectedChannelAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(connection.UploadsPlaylistId))
                throw new InvalidOperationException("Chưa lấy được danh sách phát video tải lên. Hãy kết nối lại YouTube.");

            var query = new Dictionary<string, string?>
            {
                ["part"] = "snippet,contentDetails,status",
                ["playlistId"] = connection.UploadsPlaylistId,
                ["maxResults"] = "50"
            };
            if (!string.IsNullOrWhiteSpace(pageToken))
                query["pageToken"] = pageToken;

            var accessToken = await GetAccessTokenAsync(cancellationToken);
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                QueryHelpers.AddQueryString($"{ApiBaseUrl}playlistItems", query));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var response = await CreateHttpClient().SendAsync(request, cancellationToken);
            var result = await ReadJsonAsync<PlaylistItemsResponse>(
                response,
                "Không tải được danh sách video YouTube.",
                cancellationToken);

            var videos = result.Items
                .Where(item => !string.IsNullOrWhiteSpace(item.Snippet.ResourceId.VideoId))
                .Select(item => new YouTubeVideoViewModel
                {
                    VideoId = item.Snippet.ResourceId.VideoId,
                    Title = item.Snippet.Title,
                    ThumbnailUrl = item.Snippet.Thumbnails.High?.Url ?? item.Snippet.Thumbnails.Default?.Url,
                    PublishedAt = ParseUtcDate(item.Snippet.PublishedAt),
                    PrivacyStatus = item.Status.PrivacyStatus
                })
                .ToList();

            return new YouTubeVideoListPage(videos, result.NextPageToken);
        }

        public async Task<YouTubeCommentListPage> GetCommentsAsync(
            string? pageToken,
            CancellationToken cancellationToken = default)
        {
            var connection = await GetConnectedChannelAsync(cancellationToken);
            var accessToken = await GetAccessTokenAsync(cancellationToken);
            var threads = await GetCommentThreadsAsync(
                connection.ChannelId,
                pageToken,
                accessToken,
                cancellationToken);
            var commentIds = threads.Items
                .Select(item => item.Snippet.TopLevelComment.Id)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToList();
            var logs = await _context.YouTubeAutoReplyLogs
                .AsNoTracking()
                .Where(log => commentIds.Contains(log.CommentId))
                .ToDictionaryAsync(log => log.CommentId, cancellationToken);

            var comments = threads.Items.Select(item =>
            {
                var topComment = item.Snippet.TopLevelComment;
                logs.TryGetValue(topComment.Id, out var log);
                return new YouTubeCommentViewModel
                {
                    CommentId = topComment.Id,
                    VideoId = item.Snippet.VideoId,
                    Author = topComment.Snippet.AuthorDisplayName,
                    Text = topComment.Snippet.TextOriginal ?? topComment.Snippet.TextDisplay ?? string.Empty,
                    PublishedAt = ParseUtcDate(topComment.Snippet.PublishedAt),
                    ReplyCount = item.Snippet.TotalReplyCount,
                    AutoReplyStatus = log?.Status,
                    GeneratedReply = log?.GeneratedReply,
                    AutoReplyError = log?.LastError
                };
            }).ToList();

            return new YouTubeCommentListPage(comments, threads.NextPageToken);
        }

        public async Task ProcessAutoRepliesAsync(CancellationToken cancellationToken = default)
        {
            var connection = await _context.YouTubeChannelConnections
                .FirstOrDefaultAsync(item => item.Id == ConnectionId, cancellationToken);
            if (connection == null || !connection.AutoReplyEnabled)
                return;
            if (!_geminiReplyService.IsConfigured)
                throw new InvalidOperationException("Tự trả lời đang bật nhưng Gemini:ApiKey chưa được cấu hình.");
            if (connection.AutoReplyStartedAtUtc == null)
                throw new InvalidOperationException("Thiếu thời điểm bắt đầu tự trả lời. Tắt rồi bật lại tính năng.");

            var accessToken = await GetAccessTokenAsync(cancellationToken);
            var courseContext = await BuildPublicCourseContextAsync(cancellationToken);
            var adminRules = await _luatAIService.BuildPromptRulesAsync(
                LuatAIPhamVi.YouTube,
                cancellationToken);
            var attemptedToday = await GetAutoRepliesTodayAsync(cancellationToken);
            var pageToken = (string?)null;

            for (var pageNumber = 0;
                 pageNumber < 5 && attemptedToday < DailyAutoReplyLimit;
                 pageNumber++)
            {
                var threads = await GetCommentThreadsAsync(
                    connection.ChannelId,
                    pageToken,
                    accessToken,
                    cancellationToken);
                var reachedOlderComments = false;

                foreach (var thread in threads.Items)
                {
                    if (attemptedToday >= DailyAutoReplyLimit)
                        break;

                    var topComment = thread.Snippet.TopLevelComment;
                    var publishedAt = ParseUtcDate(topComment.Snippet.PublishedAt);
                    if (publishedAt == null)
                        continue;
                    if (publishedAt <= connection.AutoReplyStartedAtUtc.Value)
                    {
                        reachedOlderComments = true;
                        break;
                    }

                    if (string.IsNullOrWhiteSpace(topComment.Id))
                        continue;

                    var log = await _context.YouTubeAutoReplyLogs
                        .FirstOrDefaultAsync(item => item.CommentId == topComment.Id, cancellationToken);
                    if (log != null &&
                        (log.Status != YouTubeAutoReplyStatus.Processing ||
                         log.UpdatedAtUtc > DateTime.UtcNow.AddMinutes(-10)))
                    {
                        continue;
                    }

                    if (log == null)
                    {
                        log = new YouTubeAutoReplyLog
                        {
                            CommentId = topComment.Id,
                            VideoId = thread.Snippet.VideoId,
                            CommentPublishedAtUtc = publishedAt.Value,
                            Status = YouTubeAutoReplyStatus.Processing
                        };
                        _context.YouTubeAutoReplyLogs.Add(log);
                    }
                    else
                    {
                        log.UpdatedAtUtc = DateTime.UtcNow;
                        log.LastError = null;
                    }
                    await _context.SaveChangesAsync(cancellationToken);

                    var authorChannelId = topComment.Snippet.AuthorChannelId.Value;
                    var commentText = topComment.Snippet.TextOriginal ?? topComment.Snippet.TextDisplay ?? string.Empty;
                    if (thread.Snippet.TotalReplyCount > 0 ||
                        string.Equals(authorChannelId, connection.ChannelId, StringComparison.Ordinal) ||
                        string.IsNullOrWhiteSpace(commentText) ||
                        commentText.Length > 5000)
                    {
                        log.Status = YouTubeAutoReplyStatus.Skipped;
                        log.LastError = "Đã bỏ qua bình luận có phản hồi, của chính kênh, trống hoặc quá dài.";
                        log.UpdatedAtUtc = DateTime.UtcNow;
                        await _context.SaveChangesAsync(cancellationToken);
                        continue;
                    }

                    YouTubeGeminiReplyDecision decision;
                    try
                    {
                        decision = await _geminiReplyService.GenerateAsync(
                            commentText,
                            courseContext,
                            adminRules,
                            cancellationToken);
                    }
                    catch (Exception exception) when (
                        exception is HttpRequestException ||
                        exception is InvalidOperationException ||
                        exception is JsonException)
                    {
                        log.Status = YouTubeAutoReplyStatus.Failed;
                        log.LastError = Truncate(exception.Message, 1500);
                        log.UpdatedAtUtc = DateTime.UtcNow;
                        await _context.SaveChangesAsync(cancellationToken);
                        _logger.LogWarning(exception, "Gemini failed for YouTube comment {CommentId}.", topComment.Id);
                        continue;
                    }

                    if (!decision.ShouldReply)
                    {
                        log.Status = YouTubeAutoReplyStatus.Skipped;
                        log.LastError = Truncate(decision.Reason, 1500);
                        log.UpdatedAtUtc = DateTime.UtcNow;
                        await _context.SaveChangesAsync(cancellationToken);
                        continue;
                    }

                    if (!await TryReserveReplyAttemptAsync(log, decision.Reply, cancellationToken))
                    {
                        log.Status = YouTubeAutoReplyStatus.Skipped;
                        log.LastError = "Đã đạt giới hạn 20 phản hồi trong ngày UTC.";
                        log.UpdatedAtUtc = DateTime.UtcNow;
                        await _context.SaveChangesAsync(cancellationToken);
                        break;
                    }
                    attemptedToday++;

                    try
                    {
                        await PostCommentReplyAsync(topComment.Id, decision.Reply, accessToken, cancellationToken);
                        log.Status = YouTubeAutoReplyStatus.Replied;
                        log.LastError = null;
                    }
                    catch (Exception exception) when (
                        exception is HttpRequestException ||
                        exception is InvalidOperationException ||
                        (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
                    {
                        log.Status = YouTubeAutoReplyStatus.Failed;
                        log.LastError = Truncate(
                            "Không xác định được YouTube đã nhận phản hồi hay chưa; kiểm tra video trước khi gửi lại. " +
                            exception.Message,
                            1500);
                        _logger.LogWarning(exception, "YouTube auto-reply failed for comment {CommentId}.", topComment.Id);
                    }

                    log.UpdatedAtUtc = DateTime.UtcNow;
                    await _context.SaveChangesAsync(cancellationToken);
                }

                if (reachedOlderComments || attemptedToday >= DailyAutoReplyLimit ||
                    string.IsNullOrWhiteSpace(threads.NextPageToken))
                    break;

                pageToken = threads.NextPageToken;
            }
        }

        private async Task<YouTubeChannelConnection> GetConnectedChannelAsync(CancellationToken cancellationToken)
        {
            return await _context.YouTubeChannelConnections
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == ConnectionId, cancellationToken)
                ?? throw new InvalidOperationException("Chưa kết nối kênh YouTube.");
        }

        private async Task<bool> TryReserveReplyAttemptAsync(
            YouTubeAutoReplyLog log,
            string reply,
            CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var dayStartUtc = now.Date;
            var nextDayStartUtc = dayStartUtc.AddDays(1);

            await using var transaction = await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);
            var count = await _context.YouTubeAutoReplyLogs
                .CountAsync(
                    item => item.AttemptedAtUtc >= dayStartUtc &&
                            item.AttemptedAtUtc < nextDayStartUtc,
                    cancellationToken);
            if (count >= DailyAutoReplyLimit)
            {
                await transaction.RollbackAsync(cancellationToken);
                return false;
            }

            log.Status = YouTubeAutoReplyStatus.Posting;
            log.GeneratedReply = reply;
            log.AttemptedAtUtc = now;
            log.UpdatedAtUtc = now;
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        private async Task<YouTubeChannelResponse> GetAuthorizedChannelAsync(
            string accessToken,
            CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                QueryHelpers.AddQueryString(
                    $"{ApiBaseUrl}channels",
                    new Dictionary<string, string?>
                    {
                        ["part"] = "snippet,contentDetails",
                        ["mine"] = "true"
                    }));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var response = await CreateHttpClient().SendAsync(request, cancellationToken);
            var result = await ReadJsonAsync<ChannelsResponse>(
                response,
                "Không đọc được thông tin kênh YouTube.",
                cancellationToken);
            return result.Items.FirstOrDefault()
                ?? throw new InvalidOperationException("Tài khoản Google chưa có kênh YouTube.");
        }

        private async Task<CommentThreadsResponse> GetCommentThreadsAsync(
            string channelId,
            string? pageToken,
            string accessToken,
            CancellationToken cancellationToken)
        {
            var query = new Dictionary<string, string?>
            {
                ["part"] = "snippet",
                ["allThreadsRelatedToChannelId"] = channelId,
                ["maxResults"] = "100",
                ["order"] = "time",
                ["textFormat"] = "plainText"
            };
            if (!string.IsNullOrWhiteSpace(pageToken))
                query["pageToken"] = pageToken;

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                QueryHelpers.AddQueryString($"{ApiBaseUrl}commentThreads", query));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var response = await CreateHttpClient().SendAsync(request, cancellationToken);
            return await ReadJsonAsync<CommentThreadsResponse>(
                response,
                "Không tải được bình luận YouTube.",
                cancellationToken);
        }

        private async Task PostCommentReplyAsync(
            string parentCommentId,
            string reply,
            string accessToken,
            CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{ApiBaseUrl}comments?part=snippet");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Content = JsonContent.Create(new
            {
                snippet = new
                {
                    parentId = parentCommentId,
                    textOriginal = reply
                }
            });
            using var response = await CreateHttpClient().SendAsync(request, cancellationToken);
            await EnsureSuccessAsync(response, "YouTube không chấp nhận được phản hồi bình luận.", cancellationToken);
        }

        private async Task<string> BuildPublicCourseContextAsync(CancellationToken cancellationToken)
        {
            var courses = await _context.KhoaHocs
                .AsNoTracking()
                .Where(course => course.TrangThai)
                .OrderBy(course => course.TenKhoaHoc)
                .Select(course => new
                {
                    course.TenKhoaHoc,
                    course.MoTaNgan,
                    course.GiaGoc,
                    course.GiaKhuyenMai,
                    course.LaMienPhi
                })
                .Take(30)
                .ToListAsync(cancellationToken);

            if (courses.Count == 0)
                return "Hiện không có thông tin khóa học công khai.";

            return string.Join(
                "\n",
                courses.Select(course =>
                {
                    var price = course.LaMienPhi
                        ? "Miễn phí"
                        : (course.GiaKhuyenMai is > 0 ? course.GiaKhuyenMai.Value : course.GiaGoc)
                            .ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " đồng";
                    var description = string.IsNullOrWhiteSpace(course.MoTaNgan)
                        ? string.Empty
                        : $" - {Truncate(course.MoTaNgan, 350)}";
                    return $"- {course.TenKhoaHoc}{description}; giá hiện tại: {price}.";
                }));
        }

        private static DateTime? ParseUtcDate(string? value)
        {
            return DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var parsed)
                ? parsed.UtcDateTime
                : null;
        }

        private static string Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
                return value ?? string.Empty;
            return value[..maxLength];
        }

        private async Task<OAuthTokenResponse> ExchangeAuthorizationCodeAsync(
            string code,
            CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, TokenEndpoint)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["code"] = code,
                    ["client_id"] = _options.ClientId,
                    ["client_secret"] = _options.ClientSecret,
                    ["redirect_uri"] = _options.RedirectUri,
                    ["grant_type"] = "authorization_code"
                })
            };
            using var response = await CreateHttpClient().SendAsync(request, cancellationToken);
            var token = await ReadJsonAsync<OAuthTokenResponse>(
                response,
                "Google không hoàn tất được kết nối YouTube.",
                cancellationToken);
            if (string.IsNullOrWhiteSpace(token.AccessToken))
                throw new InvalidOperationException("Google không trả về access token.");
            return token;
        }

        private async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
        {
            EnsureConfigured();
            var connection = await _context.YouTubeChannelConnections
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == ConnectionId, cancellationToken)
                ?? throw new InvalidOperationException("Chưa kết nối kênh YouTube.");
            var refreshToken = UnprotectRefreshToken(connection.EncryptedRefreshToken);

            using var request = new HttpRequestMessage(HttpMethod.Post, TokenEndpoint)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = _options.ClientId,
                    ["client_secret"] = _options.ClientSecret,
                    ["refresh_token"] = refreshToken,
                    ["grant_type"] = "refresh_token"
                })
            };
            using var response = await CreateHttpClient().SendAsync(request, cancellationToken);
            var token = await ReadJsonAsync<OAuthTokenResponse>(
                response,
                "Không làm mới được quyền YouTube. Hãy ngắt kết nối và kết nối lại.",
                cancellationToken);
            return token.AccessToken;
        }

        private async Task<T> ReadJsonAsync<T>(
            HttpResponseMessage response,
            string failureMessage,
            CancellationToken cancellationToken)
        {
            if (!response.IsSuccessStatusCode)
            {
                var error = await ReadErrorMessageAsync(response, cancellationToken);
                _logger.LogWarning(
                    "YouTube API request failed with status {StatusCode}: {ApiMessage}",
                    (int)response.StatusCode,
                    error);
                throw new InvalidOperationException($"{failureMessage} {error}");
            }

            var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
            return result ?? throw new InvalidOperationException("YouTube trả về phản hồi rỗng.");
        }

        private static async Task EnsureSuccessAsync(
            HttpResponseMessage response,
            string failureMessage,
            CancellationToken cancellationToken)
        {
            if (response.IsSuccessStatusCode) return;

            var error = await ReadErrorMessageAsync(response, cancellationToken);
            throw new InvalidOperationException($"{failureMessage} {error}");
        }

        private static async Task<string> ReadErrorMessageAsync(
            HttpResponseMessage response,
            CancellationToken cancellationToken)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            try
            {
                using var document = JsonDocument.Parse(body);
                if (document.RootElement.TryGetProperty("error", out var error))
                {
                    if (error.ValueKind == JsonValueKind.Object &&
                        error.TryGetProperty("message", out var message))
                        return message.GetString() ?? $"Mã HTTP {(int)response.StatusCode}.";
                    if (error.ValueKind == JsonValueKind.String)
                        return error.GetString() ?? $"Mã HTTP {(int)response.StatusCode}.";
                }

                if (document.RootElement.TryGetProperty("error_description", out var description))
                    return description.GetString() ?? $"Mã HTTP {(int)response.StatusCode}.";
            }
            catch (JsonException)
            {
                // Use a generic status message for non-JSON responses.
            }

            return $"Mã HTTP {(int)response.StatusCode}.";
        }

        private void EnsureConfigured()
        {
            if (!IsConfigured)
            {
                throw new InvalidOperationException(
                    "Chưa cấu hình YouTubeOAuth:ClientId, YouTubeOAuth:ClientSecret và RedirectUri HTTPS.");
            }
        }

        private HttpClient CreateHttpClient() => _httpClientFactory.CreateClient("YouTube");

        private string UnprotectRefreshToken(string encryptedRefreshToken)
        {
            try
            {
                return _tokenProtector.Unprotect(encryptedRefreshToken);
            }
            catch (CryptographicException exception)
            {
                throw new InvalidOperationException(
                    "Không giải mã được token YouTube. Hãy kết nối lại tài khoản; nếu website vừa chuyển máy, cần khôi phục Data Protection keys.",
                    exception);
            }
        }

        private sealed record OAuthState(string UserId, string Nonce, long ExpiresAtUnix);

        private sealed class OAuthTokenResponse
        {
            [JsonPropertyName("access_token")]
            public string AccessToken { get; set; } = string.Empty;

            [JsonPropertyName("refresh_token")]
            public string? RefreshToken { get; set; }
        }

        private sealed class VideoUploadResponse
        {
            [JsonPropertyName("id")]
            public string Id { get; set; } = string.Empty;
        }

        private sealed class ChannelsResponse
        {
            [JsonPropertyName("items")]
            public List<YouTubeChannelResponse> Items { get; set; } = [];
        }

        private sealed class YouTubeChannelResponse
        {
            [JsonPropertyName("id")]
            public string Id { get; set; } = string.Empty;

            [JsonPropertyName("snippet")]
            public YouTubeChannelSnippet Snippet { get; set; } = new();

            [JsonPropertyName("contentDetails")]
            public YouTubeChannelContentDetails ContentDetails { get; set; } = new();
        }

        private sealed class YouTubeChannelSnippet
        {
            [JsonPropertyName("title")]
            public string Title { get; set; } = string.Empty;
        }

        private sealed class YouTubeChannelContentDetails
        {
            [JsonPropertyName("relatedPlaylists")]
            public YouTubeRelatedPlaylists RelatedPlaylists { get; set; } = new();
        }

        private sealed class YouTubeRelatedPlaylists
        {
            [JsonPropertyName("uploads")]
            public string Uploads { get; set; } = string.Empty;
        }

        private sealed class PlaylistItemsResponse
        {
            [JsonPropertyName("items")]
            public List<PlaylistItem> Items { get; set; } = [];

            [JsonPropertyName("nextPageToken")]
            public string? NextPageToken { get; set; }
        }

        private sealed class PlaylistItem
        {
            [JsonPropertyName("snippet")]
            public PlaylistItemSnippet Snippet { get; set; } = new();

            [JsonPropertyName("status")]
            public PlaylistItemStatus Status { get; set; } = new();
        }

        private sealed class PlaylistItemSnippet
        {
            [JsonPropertyName("title")]
            public string Title { get; set; } = string.Empty;

            [JsonPropertyName("publishedAt")]
            public string? PublishedAt { get; set; }

            [JsonPropertyName("resourceId")]
            public PlaylistResourceId ResourceId { get; set; } = new();

            [JsonPropertyName("thumbnails")]
            public PlaylistThumbnails Thumbnails { get; set; } = new();
        }

        private sealed class PlaylistResourceId
        {
            [JsonPropertyName("videoId")]
            public string VideoId { get; set; } = string.Empty;
        }

        private sealed class PlaylistThumbnails
        {
            [JsonPropertyName("default")]
            public PlaylistThumbnail? Default { get; set; }

            [JsonPropertyName("high")]
            public PlaylistThumbnail? High { get; set; }
        }

        private sealed class PlaylistThumbnail
        {
            [JsonPropertyName("url")]
            public string? Url { get; set; }
        }

        private sealed class PlaylistItemStatus
        {
            [JsonPropertyName("privacyStatus")]
            public string PrivacyStatus { get; set; } = string.Empty;
        }

        private sealed class CommentThreadsResponse
        {
            [JsonPropertyName("items")]
            public List<CommentThread> Items { get; set; } = [];

            [JsonPropertyName("nextPageToken")]
            public string? NextPageToken { get; set; }
        }

        private sealed class CommentThread
        {
            [JsonPropertyName("snippet")]
            public CommentThreadSnippet Snippet { get; set; } = new();
        }

        private sealed class CommentThreadSnippet
        {
            [JsonPropertyName("videoId")]
            public string VideoId { get; set; } = string.Empty;

            [JsonPropertyName("totalReplyCount")]
            public int TotalReplyCount { get; set; }

            [JsonPropertyName("topLevelComment")]
            public TopLevelComment TopLevelComment { get; set; } = new();
        }

        private sealed class TopLevelComment
        {
            [JsonPropertyName("id")]
            public string Id { get; set; } = string.Empty;

            [JsonPropertyName("snippet")]
            public TopLevelCommentSnippet Snippet { get; set; } = new();
        }

        private sealed class TopLevelCommentSnippet
        {
            [JsonPropertyName("authorDisplayName")]
            public string AuthorDisplayName { get; set; } = string.Empty;

            [JsonPropertyName("authorChannelId")]
            public AuthorChannelId AuthorChannelId { get; set; } = new();

            [JsonPropertyName("textOriginal")]
            public string? TextOriginal { get; set; }

            [JsonPropertyName("textDisplay")]
            public string? TextDisplay { get; set; }

            [JsonPropertyName("publishedAt")]
            public string? PublishedAt { get; set; }
        }

        private sealed class AuthorChannelId
        {
            [JsonPropertyName("value")]
            public string Value { get; set; } = string.Empty;
        }

    }
}
