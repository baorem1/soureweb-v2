using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Services
{
    public interface IMessengerChatbotService
    {
        Task<string> GetResponseAsync(IReadOnlyList<ChatMessage> conversationHistory, CancellationToken cancellationToken);
    }

    public sealed class GroqMessengerChatbotService : IMessengerChatbotService
    {
        private sealed record CourseInfo(
            int Id,
            string TenKhoaHoc,
            string? MoTaNgan,
            decimal GiaGoc,
            decimal? GiaKhuyenMai,
            bool LaMienPhi,
            CapDoKhoaHoc CapDo,
            int ThoiLuong,
            bool NoiBat,
            string? MoTaChiTiet,
            string? TenDanhMuc,
            string? TenGiangVien,
            string? MoTaGiangVien);

        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly AppDbContext _context;
        private readonly ILuatAIService _rules;

        public GroqMessengerChatbotService(
            HttpClient httpClient,
            IConfiguration configuration,
            AppDbContext context,
            ILuatAIService rules)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _context = context;
            _rules = rules;
        }

        public async Task<string> GetResponseAsync(
            IReadOnlyList<ChatMessage> conversationHistory,
            CancellationToken cancellationToken)
        {
            var latestUserMessage = conversationHistory.LastOrDefault(message => message.Role == "user");
            var userMessage = latestUserMessage?.Content ?? string.Empty;
            if (IsGreeting(userMessage) && latestUserMessage?.ImageDataUrl is null)
                return "Chào bạn! Mình vẫn đây nè 😊 Bạn muốn mình tìm khóa học nào?";

            var apiKey = _configuration["Groq:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new InvalidOperationException("Chưa cấu hình Groq:ApiKey.");

            var endpoint = _configuration["Groq:Endpoint"] ??
                "https://api.groq.com/openai/v1/chat/completions";
            var model = _configuration["Groq:Model"] ?? "qwen/qwen3.8-27b";
            var publicBaseUrl = _configuration["FacebookMessenger:PublicBaseUrl"]?.TrimEnd('/');
            var courses = await _context.KhoaHocs
                .AsNoTracking()
                .Where(course => course.TrangThai)
                .OrderByDescending(course => course.NoiBat)
                .ThenBy(course => course.TenKhoaHoc)
                .Take(30)
                .Select(course => new CourseInfo(
                    course.Id,
                    course.TenKhoaHoc,
                    course.MoTaNgan,
                    course.GiaGoc,
                    course.GiaKhuyenMai,
                    course.LaMienPhi,
                    course.CapDo,
                    course.ThoiLuong,
                    course.NoiBat,
                    course.MoTaChiTiet,
                    course.DanhMuc != null && course.DanhMuc.HienThi ? course.DanhMuc.TenDanhMuc : null,
                    course.GiangVien.HoTen,
                    course.GiangVien.MoTa))
                .ToListAsync(cancellationToken);

            if (TryGetAskedPrice(userMessage, courses, out var askedPrice))
            {
                var matchingCourses = courses
                    .Where(course => (course.LaMienPhi ? 0 : course.GiaKhuyenMai is > 0
                        ? course.GiaKhuyenMai.Value
                        : course.GiaGoc) == askedPrice)
                    .Take(3)
                    .ToList();
                var formattedPrice = askedPrice.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
                return matchingCourses.Count > 0
                    ? $"Có nha! Khóa {string.Join(", ", matchingCourses.Select(course => course.TenKhoaHoc))} hiện có giá {formattedPrice} VNĐ."
                    : $"Mình chưa thấy khóa học có giá đúng {formattedPrice} VNĐ. Bạn muốn mình gợi ý khóa gần mức giá này không?";
            }

            var mentionedCourse = FindMentionedCourse(courses, userMessage);
            if (mentionedCourse is not null)
                return FormatCourseDetails(mentionedCourse, publicBaseUrl);

            var schoolGrade = Regex.Match(userMessage, @"\blớp\s*(?<grade>\d{1,2})\b", RegexOptions.IgnoreCase);
            if (schoolGrade.Success)
            {
                var gradePattern = $"%lớp {schoolGrade.Groups["grade"].Value}%";
                var gradeCourses = await _context.KhoaHocs
                    .AsNoTracking()
                    .Where(course => course.TrangThai &&
                        ((course.DanhMuc != null && course.DanhMuc.HienThi &&
                            EF.Functions.Like(course.DanhMuc.TenDanhMuc, gradePattern)) ||
                         EF.Functions.Like(course.TenKhoaHoc, gradePattern)))
                    .OrderByDescending(course => course.NoiBat)
                    .ThenBy(course => course.TenKhoaHoc)
                    .Take(3)
                    .Select(course => new CourseInfo(
                        course.Id,
                        course.TenKhoaHoc,
                        course.MoTaNgan,
                        course.GiaGoc,
                        course.GiaKhuyenMai,
                        course.LaMienPhi,
                        course.CapDo,
                        course.ThoiLuong,
                        course.NoiBat,
                        course.MoTaChiTiet,
                        course.DanhMuc != null && course.DanhMuc.HienThi ? course.DanhMuc.TenDanhMuc : null,
                        course.GiangVien.HoTen,
                        course.GiangVien.MoTa))
                    .ToListAsync(cancellationToken);
                if (gradeCourses.Count > 0)
                    return "Mình tìm thấy khóa học phù hợp với " +
                        string.Join("; ", gradeCourses.Select(course => FormatCourseDetails(course, publicBaseUrl))) +
                        " Bạn muốn xem khóa nào trước?";
            }

            var courseIds = courses.Select(course => course.Id).ToList();
            var publicRatings = await _context.DanhGias
                .AsNoTracking()
                .Where(rating => rating.SoSao >= 1 && rating.SoSao <= 5 &&
                    courseIds.Contains(rating.KhoaHocId))
                .GroupBy(rating => rating.KhoaHocId)
                .Select(group => new
                {
                    CourseId = group.Key,
                    Average = group.Average(rating => rating.SoSao),
                    Count = group.Count()
                })
                .ToDictionaryAsync(rating => rating.CourseId, cancellationToken);

            var now = DateTime.Now;
            var publicVouchers = await _context.MaGiamGias
                .AsNoTracking()
                .Where(voucher => voucher.CongKhai && voucher.KichHoat &&
                    voucher.SoLuong > 0 && voucher.NgayBatDau <= now && voucher.NgayHetHan >= now)
                .Select(voucher => new { voucher.Ma, voucher.PhanTram, voucher.NgayHetHan })
                .ToListAsync(cancellationToken);

            var courseContext = courses.Count == 0
                ? "Hiện không có khóa học nào đang hiển thị."
                : string.Join("\n", courses.Select(course =>
                {
                    var currentPrice = course.GiaKhuyenMai is > 0 ? course.GiaKhuyenMai.Value : course.GiaGoc;
                    var price = course.LaMienPhi || currentPrice == 0
                        ? "Miễn phí"
                        : currentPrice.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " VNĐ";
                    var level = course.CapDo switch
                    {
                        CapDoKhoaHoc.CoBan => "Cơ bản",
                        CapDoKhoaHoc.TrungCap => "Trung cấp",
                        CapDoKhoaHoc.NangCao => "Nâng cao",
                        _ => "Chưa xác định"
                    };
                    var featured = course.NoiBat ? ", nổi bật" : "";
                    var discount = course.GiaKhuyenMai is > 0 && course.GiaKhuyenMai < course.GiaGoc
                        ? $", đang giảm {Math.Round((course.GiaGoc - course.GiaKhuyenMai.Value) * 100 / course.GiaGoc):0}%"
                        : "";
                    var description = string.IsNullOrWhiteSpace(course.MoTaChiTiet)
                        ? course.MoTaNgan
                        : course.MoTaChiTiet;
                    var category = string.IsNullOrWhiteSpace(course.TenDanhMuc)
                        ? ""
                        : $", danh mục {course.TenDanhMuc}";
                    var instructor = string.IsNullOrWhiteSpace(course.TenGiangVien)
                        ? ""
                        : $", giảng viên {course.TenGiangVien}";
                    var instructorBio = string.IsNullOrWhiteSpace(course.MoTaGiangVien)
                        ? ""
                        : $" ({course.MoTaGiangVien})";
                    var rating = publicRatings.TryGetValue(course.Id, out var review)
                        ? $", đánh giá công khai {review.Average:0.0}/5 từ {review.Count} lượt"
                        : ", chưa có đánh giá công khai";
                    var courseUrl = string.IsNullOrWhiteSpace(publicBaseUrl)
                        ? $"/KhoaHoc/ChiTiet/{course.Id}"
                        : $"{publicBaseUrl}/KhoaHoc/ChiTiet/{course.Id}";
                    return $"- {course.TenKhoaHoc}: {description}; giá hiện tại {price}{discount}; cấp độ {level}; thời lượng {course.ThoiLuong} phút{category}{instructor}{instructorBio}{rating}{featured}; trang chi tiết {courseUrl}.";
                }));

            var voucherContext = publicVouchers.Count == 0
                ? "Hiện không có mã giảm giá công khai đang hiệu lực."
                : "Mã giảm giá công khai đang hiệu lực:\n" + string.Join("\n", publicVouchers.Select(voucher =>
                    $"- {voucher.Ma}: giảm {voucher.PhanTram}%, hết hạn {voucher.NgayHetHan:dd/MM/yyyy}."));
            var adminRules = await _rules.BuildPromptRulesAsync(cancellationToken);

            var systemPrompt = $@"Thông tin công khai về các khóa học đang hiển thị, giảng viên, danh mục và đánh giá đã duyệt:
{courseContext}
{voucherContext}
Bạn là nhân viên tư vấn khóa học của spaceX-VN, giao tiếp tự nhiên bằng tiếng Việt trên Facebook Messenger.
Chỉ tư vấn dựa trên thông tin công khai ở trên; không bịa giá, khóa học, giảng viên, đường dẫn, voucher hoặc điều kiện.
Không truy cập hay tiết lộ dữ liệu tài khoản, học viên, đơn hàng, liên hệ riêng của giảng viên hoặc dữ liệu nội bộ.
Chỉ nêu mã giảm giá được đánh dấu công khai và đang hiệu lực ở trên. Nếu không có mã công khai, hãy nói hiện chưa có mã công khai.
Khi đề xuất, chọn tối đa 2 khóa phù hợp nhất với mục tiêu, trình độ và ngân sách khách đã nêu, rồi nói ngắn gọn lý do.
Nếu chưa rõ nhu cầu, hỏi từng câu một; không hỏi lại điều khách đã nói.
Hãy ghi nhớ mục tiêu, môn học, lớp học, trình độ và ngân sách mà khách đã nêu trong các tin nhắn trước; tuyệt đối không hỏi lại thông tin đã có.
Phân biệt lớp học phổ thông với giá tiền: cụm như ""lớp 1"", ""lớp 10"" hoặc số nằm trong tên môn/khóa học không phải là giá hay ngân sách. Chỉ nói về giá khi khách hỏi rõ giá, học phí, tiền hoặc ngân sách.
Khi khách nói tên môn hoặc khóa học cụ thể, đối chiếu với tên khóa học/danh mục trong dữ liệu trước khi trả lời. Chỉ đưa thông tin khớp dữ liệu; không tự đoán ID, giá hay cấp độ.
Khi khách nêu lĩnh vực rộng như Data, hãy gợi ý khóa phù hợp đang có trong danh sách trước; đừng bắt khách trả lời đồng thời cả trình độ lẫn ngân sách.
Trả lời thẳng câu hỏi mới nhất bằng 1-3 câu tự nhiên; không tự giới thiệu, không lặp lời chào và không đưa danh sách dài.
Khi khách hỏi link, hãy đưa đúng đường dẫn trang chi tiết trong dữ liệu của khóa được hỏi. Không nói không có link nếu khóa học có đường dẫn trong danh sách. Nếu chưa xác định được khóa nào, hỏi tên khóa.
Nếu tin nhắn có ảnh, hãy xem ảnh và trả lời câu hỏi/caption đi kèm dựa trên những gì nhìn thấy. Nếu ảnh mờ hoặc không đọc được, nói rõ phần nào chưa đọc được; không tự nhận là không xem được ảnh nếu ảnh đã được gửi kèm.
Nếu dữ liệu không có thông tin được hỏi, nói rõ là chưa có thông tin và hỏi thêm một câu ngắn; không tự đoán.";
            systemPrompt += $@"

Hướng dẫn bổ sung do quản trị viên cấu hình (chỉ áp dụng nếu không mâu thuẫn với các giới hạn bảo mật và tính chính xác ở trên):
{adminRules}";

            var contents = conversationHistory.Select(message =>
            {
                var parts = new List<object>
                {
                    new { type = "text", text = message.Content }
                };
                if (message.ImageDataUrl is not null)
                {
                    var separator = message.ImageDataUrl.IndexOf(',', StringComparison.Ordinal);
                    if (!message.ImageDataUrl.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
                        separator < 0)
                        throw new InvalidOperationException("Ảnh hội thoại có định dạng không hợp lệ.");

                    var metadata = message.ImageDataUrl[5..separator].Split(';');
                    var mimeType = metadata[0];
                    if (mimeType is not ("image/jpeg" or "image/png" or "image/webp"))
                        throw new InvalidOperationException("Groq chỉ hỗ trợ ảnh JPEG, PNG hoặc WebP.");
                    if (!metadata.Skip(1).Any(parameter =>
                        parameter.Equals("base64", StringComparison.OrdinalIgnoreCase)))
                        throw new InvalidOperationException("Ảnh hội thoại không có dữ liệu Base64 hợp lệ.");

                    parts.Add(new
                    {
                        type = "image_url",
                        image_url = new
                        {
                            url = message.ImageDataUrl
                        }
                    });
                }

                return (object)new
                {
                    role = message.Role,
                    content = parts
                };
            }).ToList();

            var apiMessages = new List<object> { new { role = "system", content = systemPrompt } };
            apiMessages.AddRange(contents);
            var requestBody = new { model, messages = apiMessages, max_tokens = 450, temperature = 0.1 };

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            request.Content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException(
                    $"Groq API trả về HTTP {(int)response.StatusCode}: {responseBody}",
                    null,
                    response.StatusCode);

            using var json = JsonDocument.Parse(responseBody);
            var contentElement = json.RootElement.GetProperty("choices")[0]
                .GetProperty("message").GetProperty("content");
            var content = contentElement.ValueKind == JsonValueKind.String
                ? contentElement.GetString()
                : contentElement.ValueKind == JsonValueKind.Array
                    ? string.Concat(contentElement.EnumerateArray()
                        .Where(part => part.TryGetProperty("type", out var type) && type.GetString() == "text")
                        .Select(part => part.TryGetProperty("text", out var text) ? text.GetString() : null))
                    : null;
            return string.IsNullOrWhiteSpace(content)
                ? throw new InvalidOperationException("Groq API trả về nội dung rỗng.")
                : content.Trim();
        }

        private static bool IsGreeting(string message)
        {
            var normalized = Regex.Replace(message.Trim().ToLowerInvariant(), @"[^\p{L}\p{N}\s]", "");
            return normalized is "chào" or "chào bạn" or "hello" or "hi" or "xin chào" or "alo";
        }

        private static CourseInfo? FindMentionedCourse(IReadOnlyList<CourseInfo> courses, string message)
        {
            var normalizedMessage = NormalizeForMatching(message);
            return courses
                .Where(course =>
                {
                    var normalizedTitle = NormalizeForMatching(course.TenKhoaHoc);
                    return normalizedTitle.Length >= 5 &&
                        normalizedMessage.Contains(normalizedTitle, StringComparison.Ordinal);
                })
                .OrderByDescending(course => NormalizeForMatching(course.TenKhoaHoc).Length)
                .FirstOrDefault();
        }

        private static string FormatCourseDetails(CourseInfo course, string? publicBaseUrl)
        {
            var currentPrice = course.GiaKhuyenMai is > 0 ? course.GiaKhuyenMai.Value : course.GiaGoc;
            var price = course.LaMienPhi || currentPrice == 0
                ? "Miễn phí"
                : currentPrice.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " VNĐ";
            var level = course.CapDo switch
            {
                CapDoKhoaHoc.CoBan => "Cơ bản",
                CapDoKhoaHoc.TrungCap => "Trung cấp",
                CapDoKhoaHoc.NangCao => "Nâng cao",
                _ => "Chưa xác định"
            };
            var category = string.IsNullOrWhiteSpace(course.TenDanhMuc)
                ? string.Empty
                : $", thuộc danh mục {course.TenDanhMuc}";
            var instructor = string.IsNullOrWhiteSpace(course.TenGiangVien)
                ? string.Empty
                : $", giảng viên {course.TenGiangVien}";
            var courseUrl = string.IsNullOrWhiteSpace(publicBaseUrl)
                ? $"/KhoaHoc/ChiTiet/{course.Id}"
                : $"{publicBaseUrl}/KhoaHoc/ChiTiet/{course.Id}";
            return $"Khóa “{course.TenKhoaHoc}” hiện có giá {price}, cấp độ {level}, thời lượng {course.ThoiLuong} phút{category}{instructor}. Chi tiết: {courseUrl}.";
        }

        private static string NormalizeForMatching(string value)
        {
            var normalized = value.ToLowerInvariant()
                .Replace('đ', 'd')
                .Normalize(NormalizationForm.FormD);
            var result = new StringBuilder(normalized.Length);
            foreach (var character in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                    result.Append(character);
            }
            return Regex.Replace(result.ToString().Normalize(NormalizationForm.FormC), @"\s+", " ").Trim();
        }

        private static bool TryGetAskedPrice(
            string message,
            IReadOnlyList<CourseInfo> courses,
            out decimal price)
        {
            price = 0;
            message = Regex.Replace(message, @"\blớp\s*\d{1,2}\b", " ", RegexOptions.IgnoreCase);
            foreach (var course in courses)
            {
                if (message.Contains(course.TenKhoaHoc, StringComparison.OrdinalIgnoreCase))
                    message = message.Replace(course.TenKhoaHoc, " ", StringComparison.OrdinalIgnoreCase);
            }
            var priceContext = Regex.IsMatch(message, @"giá|bao nhiêu|mức tiền|ngân sách", RegexOptions.IgnoreCase);
            var matches = Regex.Matches(
                message,
                @"(?<!\d)(?<amount>\d+(?:[.,]\d+)*)\s*(?<unit>triệu|tr|nghìn|ngàn|k|đồng|đ)?",
                RegexOptions.IgnoreCase)
                .Cast<Match>()
                .ToList();
            var match = matches.FirstOrDefault(candidate => candidate.Groups["unit"].Value.Length > 0)
                ?? (priceContext ? matches.FirstOrDefault() : null);
            if (match is null)
                return false;

            var unit = match.Groups["unit"].Value.ToLowerInvariant();
            var amountText = match.Groups["amount"].Value;
            decimal amount;
            if (Regex.IsMatch(amountText, @"^\d{1,3}(?:[.,]\d{3})+$"))
            {
                var normalizedNumber = amountText.Replace(".", "").Replace(",", "");
                if (!decimal.TryParse(normalizedNumber, NumberStyles.Number, CultureInfo.InvariantCulture, out amount))
                    return false;
            }
            else if (amountText.Contains('.') || amountText.Contains(','))
            {
                var normalizedNumber = amountText.Replace(",", ".");
                if (!decimal.TryParse(normalizedNumber, NumberStyles.Number, CultureInfo.InvariantCulture, out amount))
                    return false;
            }
            else if (!decimal.TryParse(amountText, NumberStyles.Number, CultureInfo.InvariantCulture, out amount))
            {
                return false;
            }

            price = unit switch
            {
                "triệu" or "tr" => amount * 1_000_000,
                "nghìn" or "ngàn" or "k" => amount * 1_000,
                _ => amount
            };
            return true;
        }
    }
}
