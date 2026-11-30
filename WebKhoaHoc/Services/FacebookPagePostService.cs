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
                cancellationToken);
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
                .Select(item => new { item.TenKhoaHoc, InstructorName = item.GiangVien.HoTen })
                .FirstAsync(cancellationToken);
            var anonymousMessage = BuildGraduationMessage(
                courseDetails.TenKhoaHoc,
                courseDetails.InstructorName,
                null);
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

            if (student?.DongYCongKhaiTotNghiep != true)
            {
                return await AddPostIfMissingAsync(
                    eventKey,
                    FacebookPagePostType.StudentGraduated,
                    course.Id,
                    anonymousMessage,
                    null,
                    cancellationToken);
            }

            var message = BuildGraduationMessage(
                courseDetails.TenKhoaHoc,
                courseDetails.InstructorName,
                student.HoTen);
            return await AddPostIfMissingAsync(
                eventKey,
                FacebookPagePostType.StudentGraduated,
                course.Id,
                message,
                null,
                cancellationToken,
                anonymousMessage,
                student.AnhDaiDien,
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
            Uri? imageUri = null;
            if (hasImage)
            {
                if (!Uri.TryCreate(post.ImageUrl, UriKind.Absolute, out var parsedImageUri) ||
                    parsedImageUri.Scheme != Uri.UriSchemeHttps)
                {
                    throw new InvalidOperationException("Ảnh tốt nghiệp phải có URL HTTPS hợp lệ.");
                }

                imageUri = parsedImageUri;
            }

            var edge = hasImage ? "photos" : "feed";
            var endpoint =
                $"https://graph.facebook.com/{Uri.EscapeDataString(graphApiVersion)}/{Uri.EscapeDataString(pageId)}/{edge}";
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            if (hasImage)
            {
                var imagePath = GetLocalGraduationImagePath(imageUri!);
                var imageBytes = await File.ReadAllBytesAsync(imagePath, cancellationToken);
                var content = new MultipartFormDataContent();
                content.Add(new StringContent(accessToken), "access_token");
                content.Add(new StringContent(post.Message), "caption");
                var imageContent = new ByteArrayContent(imageBytes);
                imageContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                content.Add(imageContent, "source", Path.GetFileName(imagePath));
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
            string? studentName)
        {
            var student = string.IsNullOrWhiteSpace(studentName) ? "một học viên" : studentName.Trim();
            var instructor = string.IsNullOrWhiteSpace(instructorName)
                ? "đội ngũ giảng viên"
                : instructorName.Trim();

            return
                $"CHÍNH THỨC \"TỐT NGHIỆP\" KHÓA {courseName} CÙNG SPACEX-VN! 🎓✨\n\n" +
                $"Vậy là hành trình đồng hành cùng khóa {courseName} của {student} trên nền tảng spaceX-VN " +
                "đã chính thức khép lại với thật nhiều cảm xúc và kiến thức giá trị.\n\n" +
                "Từ những chuyên đề khó, những buổi luyện đề và từng câu hỏi được giải đáp, " +
                "học viên đã nỗ lực từng ngày để tự tin hơn trên hành trình chinh phục mục tiêu.\n\n" +
                "Xin gửi lời cảm ơn chân thành đến:\n" +
                $"• Thầy/Cô {instructor}: đã tận tâm truyền đạt và đồng hành cùng học viên.\n" +
                "• Hệ thống học tập spaceX-VN: với bài giảng và lộ trình học tập hỗ trợ việc tự học hiệu quả.\n" +
                "• Các bạn học viên: đã cùng thảo luận và tiếp thêm động lực cho nhau.\n\n" +
                "Hoàn thành khóa học không phải là điểm kết thúc, mà là bước đệm vững chắc cho chặng đường tiếp theo. " +
                "Chúc các sĩ tử luôn giữ vững phong độ và đạt được nguyện vọng mơ ước! 🚀🔥\n\n" +
                "#spaceX #totnghiep #chucmung";
        }

        private static string BuildCoursePublishedMessage(
            CoursePostDetails course,
            string? courseUrl)
        {
            var paragraphs = new List<string>
            {
                "🚀 TIN VUI! KHÓA HỌC MỚI ĐÃ CÓ MẶT TẠI SPACEX-VN 🎓✨",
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
            public string? InstructorName { get; init; }
            public string? CategoryName { get; init; }
        }

        private static string CreateEventKey(string value) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}
