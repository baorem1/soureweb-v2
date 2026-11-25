using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Services
{
    public interface IFacebookPagePostService
    {
        Task<bool> QueueCoursePublishedPostAsync(
            KhoaHoc course,
            string? createdByUserId,
            CancellationToken cancellationToken = default);

        Task<bool> QueueGraduationPostAsync(
            KhoaHoc course,
            string userId,
            CancellationToken cancellationToken = default);

        Task<string> PublishAsync(FacebookPagePost post, CancellationToken cancellationToken = default);
    }

    public sealed class FacebookPagePostService : IFacebookPagePostService
    {
        private readonly AppDbContext _context;
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public FacebookPagePostService(
            AppDbContext context,
            HttpClient httpClient,
            IConfiguration configuration)
        {
            _context = context;
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public Task<bool> QueueCoursePublishedPostAsync(
            KhoaHoc course,
            string? createdByUserId,
            CancellationToken cancellationToken = default)
        {
            var eventKey = CreateEventKey($"course-published:{course.Id}");
            var message = $"📣 Khóa học mới tại spaceX-VN!\n\n{course.TenKhoaHoc}";

            if (!string.IsNullOrWhiteSpace(course.MoTaNgan))
            {
                message += $"\n\n{course.MoTaNgan.Trim()}";
            }

            var courseUrl = BuildCourseUrl(course.Id);
            if (courseUrl != null)
            {
                message += $"\n\nTìm hiểu khóa học: {courseUrl}";
            }

            return AddPostIfMissingAsync(
                eventKey,
                FacebookPagePostType.CoursePublished,
                course.Id,
                message,
                createdByUserId,
                cancellationToken);
        }

        public async Task<bool> QueueGraduationPostAsync(
            KhoaHoc course,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var eventKey = CreateEventKey($"student-graduated:{userId}:{course.Id}");
            var anonymousMessage =
                $"🎓 Chúc mừng một học viên đã hoàn thành khóa học \"{course.TenKhoaHoc}\"!\n\n" +
                "Cảm ơn bạn đã học tập cùng spaceX-VN. Chúc bạn tiếp tục thành công trên hành trình của mình!";
            var student = await _context.ApplicationUsers
                .AsNoTracking()
                .Where(user => user.Id == userId)
                .Select(user => new
                {
                    user.HoTen,
                    user.AnhDaiDien,
                    user.DongYCongKhaiTotNghiep
                })
                .FirstOrDefaultAsync(cancellationToken);

            return await AddPostIfMissingAsync(
                eventKey,
                FacebookPagePostType.StudentGraduated,
                course.Id,
                student?.DongYCongKhaiTotNghiep == true
                    ? $"🎓 Chúc mừng {student.HoTen ?? "một học viên"} đã hoàn thành khóa học \"{course.TenKhoaHoc}\"!\n\n" +
                      "Cảm ơn bạn đã học tập cùng spaceX-VN. Chúc bạn tiếp tục thành công trên hành trình của mình!"
                    : anonymousMessage,
                null,
                cancellationToken,
                student?.DongYCongKhaiTotNghiep == true ? anonymousMessage : null,
                student?.DongYCongKhaiTotNghiep == true
                    ? BuildAvatarUrl(student.AnhDaiDien)
                    : null,
                student?.DongYCongKhaiTotNghiep == true ? userId : null);
        }

        public async Task<string> PublishAsync(FacebookPagePost post, CancellationToken cancellationToken = default)
        {
            var pageId = _configuration["FacebookMessenger:PageId"];
            var accessToken = _configuration["FacebookMessenger:PageAccessToken"];
            var graphApiVersion = _configuration["FacebookMessenger:GraphApiVersion"];
            if (string.IsNullOrWhiteSpace(pageId) ||
                string.IsNullOrWhiteSpace(accessToken) ||
                string.IsNullOrWhiteSpace(graphApiVersion))
            {
                throw new InvalidOperationException(
                    "Thiếu FacebookMessenger:PageId, PageAccessToken hoặc GraphApiVersion trong User Secrets.");
            }

            if (string.IsNullOrWhiteSpace(post.Message))
            {
                throw new ArgumentException("Nội dung bài đăng không được để trống.", nameof(post));
            }

            var hasImage = !string.IsNullOrWhiteSpace(post.ImageUrl);
            if (hasImage &&
                (!Uri.TryCreate(post.ImageUrl, UriKind.Absolute, out var imageUri) ||
                 imageUri.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException("Ảnh đại diện phải có URL HTTPS công khai để Facebook tải được.");
            }

            var edge = hasImage ? "photos" : "feed";
            var endpoint =
                $"https://graph.facebook.com/{Uri.EscapeDataString(graphApiVersion)}/{Uri.EscapeDataString(pageId)}/{edge}";
            var fields = new Dictionary<string, string>
            {
                ["access_token"] = accessToken
            };
            if (hasImage)
            {
                fields["url"] = post.ImageUrl!;
                fields["caption"] = post.Message;
            }
            else
            {
                fields["message"] = post.Message;
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new FormUrlEncodedContent(fields)
            };

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var errorMessage = $"Meta Graph API trả về HTTP {(int)response.StatusCode}.";
                try
                {
                    using var errorDocument = JsonDocument.Parse(responseBody);
                    if (errorDocument.RootElement.TryGetProperty("error", out var error) &&
                        error.TryGetProperty("message", out var messageElement) &&
                        messageElement.ValueKind == JsonValueKind.String)
                    {
                        errorMessage = messageElement.GetString() ?? errorMessage;
                    }
                }
                catch (JsonException)
                {
                    // Keep the status-only diagnostic when Meta returns a non-JSON response.
                }

                throw new HttpRequestException(
                    $"Không đăng được bài lên Facebook: {errorMessage}",
                    null,
                    response.StatusCode);
            }

            using var result = JsonDocument.Parse(responseBody);
            var idElement = result.RootElement.TryGetProperty("post_id", out var postIdElement)
                ? postIdElement
                : result.RootElement.TryGetProperty("id", out var photoIdElement)
                    ? photoIdElement
                    : default;
            if (idElement.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(idElement.GetString()))
            {
                throw new InvalidOperationException("Facebook không xác nhận ID bài đăng.");
            }

            return idElement.GetString()!;
        }

        private async Task<bool> AddPostIfMissingAsync(
            string eventKey,
            FacebookPagePostType type,
            int courseId,
            string message,
            string? createdByUserId,
            CancellationToken cancellationToken,
            string? anonymousMessage = null,
            string? imageUrl = null,
            string? studentUserId = null)
        {
            var alreadyQueued = await _context.FacebookPagePosts
                .AnyAsync(post => post.EventKey == eventKey, cancellationToken);
            if (alreadyQueued)
            {
                return false;
            }

            var post = new FacebookPagePost
            {
                EventKey = eventKey,
                Type = type,
                Status = FacebookPagePostStatus.PendingPublish,
                KhoaHocId = courseId,
                Message = message,
                CreatedByUserId = createdByUserId,
                AnonymousMessage = anonymousMessage,
                ImageUrl = imageUrl,
                StudentUserId = studentUserId
            };
            _context.FacebookPagePosts.Add(post);

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (
                exception.InnerException is SqlException { Number: 2601 or 2627 })
            {
                _context.Entry(post).State = EntityState.Detached;
                return false;
            }

            return true;
        }

        private string? BuildCourseUrl(int courseId)
        {
            var siteUrl = _configuration["FacebookPage:SiteUrl"]?.TrimEnd('/');
            if (string.IsNullOrWhiteSpace(siteUrl))
            {
                return null;
            }

            if (!Uri.TryCreate(siteUrl, UriKind.Absolute, out var baseUri) ||
                (baseUri.Scheme != Uri.UriSchemeHttps && baseUri.Scheme != Uri.UriSchemeHttp))
            {
                throw new InvalidOperationException(
                    "FacebookPage:SiteUrl phải là URL http hoặc https tuyệt đối.");
            }

            return new Uri(baseUri, $"/KhoaHoc/ChiTiet/{courseId}").AbsoluteUri;
        }

        private string? BuildAvatarUrl(string? avatar)
        {
            if (string.IsNullOrWhiteSpace(avatar))
            {
                return null;
            }

            if (Uri.TryCreate(avatar, UriKind.Absolute, out var absoluteAvatar))
            {
                var absoluteUrl = absoluteAvatar.AbsoluteUri;
                return absoluteAvatar.Scheme == Uri.UriSchemeHttps && absoluteUrl.Length <= 2048
                    ? absoluteUrl
                    : null;
            }

            var siteUrl = _configuration["FacebookPage:SiteUrl"]?.TrimEnd('/');
            if (string.IsNullOrWhiteSpace(siteUrl) ||
                !Uri.TryCreate(siteUrl, UriKind.Absolute, out var baseUri) ||
                baseUri.Scheme != Uri.UriSchemeHttps)
            {
                return null;
            }

            var publicUrl = new Uri(new Uri(siteUrl.TrimEnd('/') + "/"), avatar.TrimStart('/')).AbsoluteUri;
            return publicUrl.Length <= 2048 ? publicUrl : null;
        }

        private static string CreateEventKey(string value) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}
