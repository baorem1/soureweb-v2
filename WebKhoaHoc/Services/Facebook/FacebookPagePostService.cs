using System.Globalization;
using System.Net.Http.Headers;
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
        private readonly IWebHostEnvironment _environment;

        public FacebookPagePostService(
            AppDbContext context,
            HttpClient httpClient,
            IConfiguration configuration,
            IWebHostEnvironment environment)
        {
            _context = context;
            _httpClient = httpClient;
            _configuration = configuration;
            _environment = environment;
        }

        public async Task<bool> QueueCoursePublishedPostAsync(
            KhoaHoc course,
            string? createdByUserId,
            CancellationToken cancellationToken = default)
        {
            var eventKey = CreateEventKey($"course-published:{course.Id}");
            var courseDetails = await _context.KhoaHocs
                .AsNoTracking()
                .Where(item => item.Id == course.Id)
                .Select(item => new CoursePostDetails
                {
                    TenKhoaHoc = item.TenKhoaHoc,
                    MoTaNgan = item.MoTaNgan,
                    CapDo = item.CapDo,
                    ThoiLuong = item.ThoiLuong,
                    GiaGoc = item.GiaGoc,
                    GiaKhuyenMai = item.GiaKhuyenMai,
                    LaMienPhi = item.LaMienPhi,
                    ImageUrl = item.AnhBia,
                    InstructorName = item.GiangVien.HoTen,
                    CategoryName = item.DanhMuc.TenDanhMuc
                })
                .FirstAsync(cancellationToken);
            var courseUrl = BuildCourseUrl(course.Id);
            var message = BuildCoursePublishedMessage(courseDetails, courseUrl);

            return await AddPostIfMissingAsync(
                eventKey,
                FacebookPagePostType.CoursePublished,
                course.Id,
                message,
                createdByUserId,
                cancellationToken,
                imageUrl: courseDetails.ImageUrl);
        }

        public async Task<bool> QueueGraduationPostAsync(
            KhoaHoc course,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var eventKey = CreateEventKey($"student-graduated:{userId}:{course.Id}");
            var courseDetails = await _context.KhoaHocs
                .AsNoTracking()
                .Where(item => item.Id == course.Id)
                .Select(item => new
                {
                    item.TenKhoaHoc,
                    item.CapDo,
                    InstructorName = item.GiangVien.HoTen,
                    CategoryName = item.DanhMuc.TenDanhMuc,
                    CourseImageUrl = item.AnhBia
                })
                .FirstAsync(cancellationToken);
            var student = await _context.ApplicationUsers
                .AsNoTracking()
                .Where(item => item.Id == userId)
                .Select(item => new
                {
                    item.HoTen,
                    item.AnhDaiDien
                })
                .FirstOrDefaultAsync(cancellationToken);
            var message = BuildGraduationMessage(
                courseDetails.TenKhoaHoc,
                courseDetails.InstructorName,
                courseDetails.CategoryName,
                courseDetails.CapDo,
                student?.HoTen);
            var studentAvatar = string.IsNullOrWhiteSpace(student?.AnhDaiDien)
                ? ApplicationUser.DefaultAvatarUrl
                : student.AnhDaiDien;

            return await AddPostIfMissingAsync(
                eventKey,
                FacebookPagePostType.StudentGraduated,
                course.Id,
                message,
                null,
                cancellationToken,
                null,
                studentAvatar,
                userId);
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
            string? imagePath = null;
            if (hasImage)
            {
                if (post.Type == FacebookPagePostType.CoursePublished ||
                    (post.Type == FacebookPagePostType.StudentGraduated &&
                     IsSupportedCourseImageUrl(post.ImageUrl!)))
                {
                    imagePath = GetLocalCourseImagePath(post.ImageUrl!);
                }
                else
                {
                    if (!Uri.TryCreate(post.ImageUrl, UriKind.Absolute, out var imageUri) ||
                        imageUri.Scheme != Uri.UriSchemeHttps)
                    {
                        throw new InvalidOperationException("Ảnh bài đăng phải có URL HTTPS hợp lệ.");
                    }

                    imagePath = GetLocalGraduationImagePath(imageUri);
                }
            }

            var edge = hasImage ? "photos" : "feed";
            var endpoint =
                $"https://graph.facebook.com/{Uri.EscapeDataString(graphApiVersion)}/{Uri.EscapeDataString(pageId)}/{edge}";
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            if (hasImage)
            {
                var imageBytes = await File.ReadAllBytesAsync(imagePath!, cancellationToken);
                var extension = Path.GetExtension(imagePath);
                var contentType = extension.ToLowerInvariant() switch
                {
                    ".png" => "image/png",
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".webp" => "image/webp",
                    _ => throw new InvalidOperationException("Định dạng ảnh bài đăng không được hỗ trợ.")
                };
                var uploadFileName = Path.GetFileName(imagePath);
                if (contentType == "image/webp")
                {
                    using var bitmap = SkiaSharp.SKBitmap.Decode(imageBytes)
                        ?? throw new InvalidDataException("Không đọc được ảnh khóa học.");
                    using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
                    using var encoded = image.Encode(SkiaSharp.SKEncodedImageFormat.Jpeg, 90)
                        ?? throw new InvalidDataException("Không thể chuyển đổi ảnh khóa học.");
                    imageBytes = encoded.ToArray();
                    contentType = "image/jpeg";
                    uploadFileName = Path.ChangeExtension(uploadFileName, ".jpg");
                }

                var content = new MultipartFormDataContent();
                content.Add(new StringContent(accessToken), "access_token");
                content.Add(new StringContent(post.Message), "caption");
                var imageContent = new ByteArrayContent(imageBytes);
                imageContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
                content.Add(imageContent, "source", uploadFileName);
                request.Content = content;
            }
            else
            {
                request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["access_token"] = accessToken,
                    ["message"] = post.Message
                });
            }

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

        private string GetLocalGraduationImagePath(Uri imageUri)
        {
            const string generatedImagePrefix = "/uploads/facebook-graduation/";
            var imageUrlPath = Uri.UnescapeDataString(imageUri.AbsolutePath);
            var fileName = Path.GetFileName(imageUrlPath);
            if (!imageUrlPath.StartsWith(generatedImagePrefix, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(Path.GetExtension(fileName), ".png", StringComparison.OrdinalIgnoreCase) ||
                !Guid.TryParseExact(Path.GetFileNameWithoutExtension(fileName), "N", out _))
            {
                throw new InvalidOperationException("Chỉ hỗ trợ ảnh tốt nghiệp được tạo bởi hệ thống.");
            }

            var webRoot = _environment.WebRootPath
                ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
            var imagePath = Path.GetFullPath(Path.Combine(
                webRoot,
                "uploads",
                "facebook-graduation",
                fileName));
            if (!File.Exists(imagePath))
            {
                throw new FileNotFoundException("Không tìm thấy ảnh tốt nghiệp trên máy chủ.", imagePath);
            }

            return imagePath;
        }

        private string GetLocalCourseImagePath(string imageUrl)
        {
            if (!TryGetCourseImageUrlPath(imageUrl, out var imagePath))
            {
                throw new InvalidOperationException("Chỉ hỗ trợ ảnh khóa học đã tải lên website.");
            }

            var fileName = Path.GetFileName(imagePath);
            var webRoot = _environment.WebRootPath
                ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
            var courseImageDirectory = Path.GetFullPath(Path.Combine(webRoot, "uploads", "khoahoc"));
            var fullPath = Path.GetFullPath(Path.Combine(courseImageDirectory, fileName));
            var directoryPrefix = courseImageDirectory.TrimEnd(Path.DirectorySeparatorChar) +
                Path.DirectorySeparatorChar;
            if (!fullPath.StartsWith(directoryPrefix, StringComparison.OrdinalIgnoreCase) ||
                !File.Exists(fullPath))
            {
                throw new FileNotFoundException("Không tìm thấy ảnh khóa học trên máy chủ.", fullPath);
            }

            return fullPath;
        }

        internal static bool IsSupportedCourseImageUrl(string imageUrl)
        {
            return TryGetCourseImageUrlPath(imageUrl, out _);
        }

        private static bool TryGetCourseImageUrlPath(string imageUrl, out string imagePath)
        {
            const string courseImagePrefix = "/uploads/khoahoc/";
            var imageUrlPath = imageUrl.StartsWith("/", StringComparison.Ordinal)
                ? imageUrl
                : Uri.TryCreate(imageUrl, UriKind.Absolute, out var imageUri) &&
                  (imageUri.Scheme == Uri.UriSchemeHttp || imageUri.Scheme == Uri.UriSchemeHttps)
                    ? imageUri.AbsolutePath
                    : string.Empty;
            imagePath = Uri.UnescapeDataString(imageUrlPath);
            var fileName = Path.GetFileName(imagePath);
            var extension = Path.GetExtension(fileName);
            if (!imagePath.StartsWith(courseImagePrefix, StringComparison.OrdinalIgnoreCase) ||
                !(extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
                  extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                  extension.Equals(".png", StringComparison.OrdinalIgnoreCase) ||
                  extension.Equals(".webp", StringComparison.OrdinalIgnoreCase)))
            {
                imagePath = string.Empty;
                return false;
            }

            return true;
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

        private static string BuildGraduationMessage(
            string courseName,
            string? instructorName,
            string? categoryName,
            CapDoKhoaHoc level,
            string? studentName)
        {
            var student = string.IsNullOrWhiteSpace(studentName)
                ? "một học viên"
                : studentName.Trim();
            var details = new List<string>
            {
                $"• Khóa học: {courseName}",
                $"• Cấp độ: {GetCourseLevel(level)}"
            };
            if (!string.IsNullOrWhiteSpace(categoryName))
                details.Add($"• Danh mục: {categoryName}");
            if (!string.IsNullOrWhiteSpace(instructorName))
                details.Add($"• Giảng viên: {instructorName}");

            return
                $"🎉 HOÀN THÀNH KHÓA {courseName} CÙNG SPACEX-VN • ACADEMY! 🎓✨\n\n" +
                $"Chúc mừng {student} đã hoàn thành nội dung khóa học {courseName} trên hệ thống SpaceX-VN.\n\n" +
                string.Join("\n", details) +
                "\n• Trạng thái: Đã hoàn thành khóa học\n\n" +
                "Hoàn thành chặng này là bước đệm để bạn tiếp tục luyện tập và chinh phục những bài học tiếp theo. Hẹn gặp lại ở lộ trình kế tiếp! 🚀🔥\n\n" +
                "#SpaceXVN #SpaceXAcademy #HoanThanhKhoaHoc #HocTrucTuyen";
        }

        private static string BuildCoursePublishedMessage(
            CoursePostDetails course,
            string? courseUrl)
        {
            var paragraphs = new List<string>
            {
                "🚀 TIN VUI! KHÓA HỌC MỚI ĐÃ CÓ MẶT TẠI SpaceX-VN • Academy 🎓✨",
                $"Bạn đang tìm một lộ trình học tập rõ ràng để củng cố kiến thức và tiến gần hơn tới mục tiêu của mình? " +
                $"Khóa học {course.TenKhoaHoc} đã sẵn sàng đồng hành cùng bạn!"
            };

            var details = new List<string>
            {
                $"📚 Khóa học: {course.TenKhoaHoc}"
            };
            if (!string.IsNullOrWhiteSpace(course.InstructorName))
            {
                details.Add($"👨‍🏫 Giảng viên: {course.InstructorName}");
            }

            if (!string.IsNullOrWhiteSpace(course.CategoryName))
            {
                details.Add($"📂 Danh mục: {course.CategoryName}");
            }

            details.Add($"📈 Cấp độ: {GetCourseLevel(course.CapDo)}");
            if (course.ThoiLuong > 0)
            {
                details.Add($"⏱️ Thời lượng: {FormatCourseDuration(course.ThoiLuong)}");
            }

            var tuition = course.LaMienPhi
                ? "Miễn phí"
                : $"{(course.GiaKhuyenMai is > 0 ? course.GiaKhuyenMai.Value : course.GiaGoc).ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))}đ";
            details.Add($"💰 Học phí: {tuition}");
            paragraphs.Add(string.Join("\n", details));

            var description = course.MoTaNgan?.Trim();
            if (!string.IsNullOrWhiteSpace(description) && description.Length >= 20)
            {
                paragraphs.Add($"✨ Giới thiệu khóa học:\n{description}");
            }

            paragraphs.Add(
                "Hãy khám phá nội dung bài học và lộ trình chi tiết để xem khóa học có phù hợp với mục tiêu của bạn không. " +
                "Bắt đầu học ngay hôm nay, chủ động từng bước và bền bỉ tiến về phía trước! 💪");

            if (courseUrl != null)
            {
                paragraphs.Add($"🔗 Xem chương trình và thông tin khóa học tại đây:\n{courseUrl}");
            }

            paragraphs.Add("#spaceXVN #khoahocmoi #hoctructuyen");
            return string.Join("\n\n", paragraphs);
        }

        private static string GetCourseLevel(CapDoKhoaHoc level) => level switch
        {
            CapDoKhoaHoc.CoBan => "Cơ bản",
            CapDoKhoaHoc.TrungCap => "Trung cấp",
            CapDoKhoaHoc.NangCao => "Nâng cao",
            _ => "Đang cập nhật"
        };

        private static string FormatCourseDuration(int minutes)
        {
            var hours = Math.DivRem(minutes, 60, out var remainingMinutes);
            if (hours == 0)
            {
                return $"{remainingMinutes} phút";
            }

            return remainingMinutes == 0
                ? $"{hours} giờ"
                : $"{hours} giờ {remainingMinutes} phút";
        }

        private sealed class CoursePostDetails
        {
            public string TenKhoaHoc { get; init; } = string.Empty;
            public string? MoTaNgan { get; init; }
            public CapDoKhoaHoc CapDo { get; init; }
            public int ThoiLuong { get; init; }
            public decimal GiaGoc { get; init; }
            public decimal? GiaKhuyenMai { get; init; }
            public bool LaMienPhi { get; init; }
            public string? ImageUrl { get; init; }
            public string? InstructorName { get; init; }
            public string? CategoryName { get; init; }
        }

        private static string CreateEventKey(string value) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}
