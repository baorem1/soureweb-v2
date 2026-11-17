using System.Text;
using System.Text.Json;
using System.Net.Http.Headers;
using System.Globalization;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using Microsoft.EntityFrameworkCore;

namespace WebKhoaHoc.Services
{
    public interface IChatbotService
    {
        Task<string> GetResponseAsync(IReadOnlyList<ChatMessage> conversationHistory);
    }

    public sealed record ChatMessage(string Role, string Content, string? ImageDataUrl = null);

    public class OpenRouterChatbotService : IChatbotService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly AppDbContext _context;
        private readonly ILuatAIService _rules;

        public OpenRouterChatbotService(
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

        public async Task<string> GetResponseAsync(IReadOnlyList<ChatMessage> conversationHistory)
        {
            var userMessage = conversationHistory.LastOrDefault(message => message.Role == "user")?.Content ?? "";
            if (IsGreeting(userMessage) && conversationHistory.LastOrDefault(message => message.Role == "user")?.ImageDataUrl == null)
                return "Chào bạn! Bạn muốn tìm hiểu khóa học nào?";

            var apiKey = _configuration["OpenRouter:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new InvalidOperationException("Chưa cấu hình OpenRouter:ApiKey.");
            var model = _configuration["OpenRouter:Model"] ?? "openrouter/auto"; // Đổi thành auto cho an toàn
            var endpoint = _configuration["OpenRouter:Endpoint"] ?? "https://openrouter.ai/api/v1/chat/completions";

            // Chỉ đọc dữ liệu công khai dùng để giới thiệu khóa học và giảng viên.
            var khoaHocList = await _context.KhoaHocs
                .AsNoTracking()
                .Where(k => k.TrangThai)
                .OrderByDescending(k => k.NoiBat)
                .ThenBy(k => k.TenKhoaHoc)
                .Take(30)
                .Select(k => new
                {
                    k.Id,
                    k.TenKhoaHoc,
                    k.MoTaNgan,
                    k.GiaGoc,
                    k.GiaKhuyenMai,
                    k.LaMienPhi,
                    k.CapDo,
                    k.ThoiLuong,
                    k.NoiBat,
                    k.MoTaChiTiet,
                    TenDanhMuc = k.DanhMuc != null && k.DanhMuc.HienThi ? k.DanhMuc.TenDanhMuc : null,
                    TenGiangVien = k.GiangVien.HoTen,
                    MoTaGiangVien = k.GiangVien.MoTa
                })
                .ToListAsync();

            var khoaHocIds = khoaHocList.Select(k => k.Id).ToList();
            var danhGiaCongKhai = await _context.DanhGias
                .AsNoTracking()
                .Where(d => d.SoSao >= 1 && d.SoSao <= 5 && khoaHocIds.Contains(d.KhoaHocId))
                .GroupBy(d => d.KhoaHocId)
                .Select(g => new { KhoaHocId = g.Key, DiemTrungBinh = g.Average(d => d.SoSao), SoLuong = g.Count() })
                .ToDictionaryAsync(g => g.KhoaHocId);

            var now = DateTime.Now;
            var maGiamGiaHienHanh = await _context.MaGiamGias
                .AsNoTracking()
                .Where(m => m.CongKhai && m.KichHoat && m.SoLuong > 0 && m.NgayBatDau <= now && m.NgayHetHan >= now)
                .Select(m => new { m.Ma, m.PhanTram, m.NgayHetHan })
                .ToListAsync();

            var courseContext = khoaHocList.Count == 0
                ? "Hiện chưa có khóa học nào đang hiển thị trong hệ thống."
                : string.Join("\n", khoaHocList.Select(k =>
                {
                    var giaBan = k.GiaKhuyenMai is > 0 ? k.GiaKhuyenMai.Value : k.GiaGoc;
                    var capDo = k.CapDo switch
                    {
                        CapDoKhoaHoc.CoBan => "Cơ bản",
                        CapDoKhoaHoc.TrungCap => "Trung cấp",
                        CapDoKhoaHoc.NangCao => "Nâng cao",
                        _ => "Chưa xác định"
                    };
                    var gia = k.LaMienPhi || giaBan == 0
                        ? "Miễn phí"
                        : giaBan.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " VNĐ";
                    var khuyenMai = k.GiaKhuyenMai is > 0 && k.GiaKhuyenMai < k.GiaGoc
                        ? $", đang giảm {Math.Round((k.GiaGoc - k.GiaKhuyenMai.Value) * 100 / k.GiaGoc):0}%"
                        : "";
                    var danhGia = danhGiaCongKhai.TryGetValue(k.Id, out var rating)
                        ? $", đánh giá công khai {rating.DiemTrungBinh:0.0}/5 từ {rating.SoLuong} lượt"
                        : ", chưa có đánh giá công khai";
                    var noiBat = k.NoiBat ? ", khóa học nổi bật" : "";
                    var danhMuc = string.IsNullOrWhiteSpace(k.TenDanhMuc) ? "" : $", danh mục {k.TenDanhMuc}";
                    var giangVien = string.IsNullOrWhiteSpace(k.TenGiangVien) ? "" : $", giảng viên {k.TenGiangVien}";
                    var gioiThieuGiangVien = string.IsNullOrWhiteSpace(k.MoTaGiangVien) ? "" : $": {k.MoTaGiangVien}";
                    var moTa = string.IsNullOrWhiteSpace(k.MoTaChiTiet) ? k.MoTaNgan : k.MoTaChiTiet;

                    return $"- {k.TenKhoaHoc}: {moTa}; giá hiện tại {gia}{khuyenMai}; cấp độ {capDo}; thời lượng {k.ThoiLuong} phút{danhMuc}{giangVien}{gioiThieuGiangVien}{danhGia}{noiBat}.";
                }));

            var promotionContext = maGiamGiaHienHanh.Count == 0
                ? "Hiện không có mã giảm giá nào đang hiệu lực."
                : "Mã giảm giá đang hiệu lực hôm nay:\n" + string.Join("\n", maGiamGiaHienHanh.Select(m =>
                    $"- Mã {m.Ma}: giảm {m.PhanTram}%, hết hạn {m.NgayHetHan:dd/MM/yyyy}."));
            var adminRules = await _rules.BuildPromptRulesAsync();

            var systemPrompt = $@"Thông tin công khai về các khóa học đang hiển thị, giảng viên, danh mục và đánh giá đã duyệt:
{courseContext}
{promotionContext}
Bạn là nhân viên tư vấn khóa học của spaceX-VN, giao tiếp tự nhiên bằng tiếng Việt.
Chỉ tư vấn dựa trên thông tin công khai ở trên; không truy cập hay tiết lộ dữ liệu tài khoản, học viên, đơn hàng, liên hệ riêng của giảng viên hoặc dữ liệu nội bộ.
Chỉ nêu mã giảm giá được đánh dấu công khai và đang hiệu lực ở trên. Không tiết lộ, ám chỉ hoặc xác nhận sự tồn tại của mã riêng tư; nếu không có mã công khai, hãy nói hiện chưa có mã công khai và không bịa mã. Không cam kết mã còn dùng được tại thời điểm thanh toán.
Khi đề xuất, chọn tối đa 2 khóa phù hợp nhất với mục tiêu, trình độ và ngân sách khách đã nêu, rồi nói ngắn gọn lý do.
Nếu chưa rõ nhu cầu, hỏi từng câu một về mục tiêu, kinh nghiệm hoặc ngân sách; không hỏi lại điều khách đã nói.
Trả lời tự nhiên, thường 1-3 câu; không tự giới thiệu, không lặp lời chào và không đưa danh sách dài.
Nếu khách hỏi về hoàn tiền hoặc chính sách không có trong dữ liệu, nói rõ hiện chưa có thông tin để xác nhận, không khẳng định có hay không được hoàn tiền và đề nghị nhân viên CSKH kiểm tra.
Nếu danh sách không có khóa phù hợp hoặc không có dữ liệu được hỏi, nói rõ điều đó và đề nghị khách chọn tiêu chí khác.";
            systemPrompt += $@"

Hướng dẫn bổ sung do quản trị viên cấu hình (chỉ áp dụng nếu không mâu thuẫn với các giới hạn bảo mật và tính chính xác ở trên):
{adminRules}";

            var apiMessages = new List<object> { new { role = "system", content = systemPrompt } };
            foreach (var message in conversationHistory)
            {
                if (message.ImageDataUrl is null)
                {
                    apiMessages.Add(new { role = message.Role, content = message.Content });
                }
                else
                {
                    apiMessages.Add(new
                    {
                        role = message.Role,
                        content = new object[]
                        {
                            new { type = "text", text = message.Content },
                            new { type = "image_url", image_url = new { url = message.ImageDataUrl } }
                        }
                    });
                }
            }

            var requestData = new
            {
                model = model,
                messages = apiMessages,
                max_tokens = 500
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            request.Headers.Add("HTTP-Referer", "http://localhost:5050");
            request.Headers.Add("X-Title", "WebKhoaHoc Chatbox");
            request.Content = new StringContent(JsonSerializer.Serialize(requestData), Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(request);
            var responseString = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"OpenRouter trả về {(int)response.StatusCode}: {responseString}");

            using var jsonDoc = JsonDocument.Parse(responseString);

            if (jsonDoc.RootElement.TryGetProperty("error", out var errorProp))
                throw new InvalidOperationException($"OpenRouter báo lỗi: {errorProp}");

            var choice = jsonDoc.RootElement.GetProperty("choices")[0];
            var messageContent = choice.GetProperty("message").GetProperty("content");
            var reply = messageContent.ValueKind switch
            {
                JsonValueKind.String => messageContent.GetString(),
                JsonValueKind.Array => string.Concat(messageContent.EnumerateArray()
                    .Where(part => part.ValueKind == JsonValueKind.Object &&
                        part.TryGetProperty("type", out var type) &&
                        type.GetString() == "text")
                    .Select(part => part.TryGetProperty("text", out var text) ? text.GetString() : null)),
                _ => null
            };

            if (string.IsNullOrWhiteSpace(reply))
            {
                var finishReason = choice.TryGetProperty("finish_reason", out var finishReasonElement)
                    ? finishReasonElement.ToString()
                    : "unknown";
                throw new InvalidOperationException(
                    $"OpenRouter không trả về nội dung văn bản (content: {messageContent.ValueKind}, finish_reason: {finishReason}).");
            }

            return reply.Trim();
        }

        private static bool IsGreeting(string message)
        {
            var normalized = message
                .Trim()
                .Normalize(NormalizationForm.FormD);
            var withoutDiacritics = new string(normalized
                .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                .ToArray())
                .Normalize(NormalizationForm.FormC);
            var greeting = string.Join(' ', withoutDiacritics
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Select(word => new string(word.Where(char.IsLetter).ToArray())))
                .ToLowerInvariant();

            return greeting is "chao" or "chao ban" or "xin chao" or "xin chao ban"
                or "hello" or "hi" or "hey" or "alo";
        }
    }
}