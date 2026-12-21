using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WebKhoaHoc.Areas.Admin.Models;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Services
{
    public sealed class GeminiAdminAgentService : IAdminAgentService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILuatAIService _luatAIService;

        public GeminiAdminAgentService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILuatAIService luatAIService)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _luatAIService = luatAIService;
        }

        public async Task<string> AskAsync(
            string question,
            string reportContext,
            IReadOnlyList<AdminAgentChatMessage> history,
            CancellationToken cancellationToken = default)
        {
            var apiKey = _configuration["Gemini:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException(
                    "Agent chưa được cấu hình Gemini. Hãy lưu Gemini:ApiKey bằng User Secrets rồi khởi động lại website.");
            }

            var configuredModel = _configuration["Gemini:Model"];
            var model = string.IsNullOrWhiteSpace(configuredModel)
                ? "gemini-3.5-flash-lite"
                : configuredModel;
            var configuredFallbackModel = _configuration["Gemini:FallbackModel"];
            var fallbackModel = string.IsNullOrWhiteSpace(configuredFallbackModel)
                ? "gemini-3.8-flash"
                : configuredFallbackModel;
            var adminRules = await _luatAIService.BuildPromptRulesAsync(
                LuatAIPhamVi.GeminiStats,
                cancellationToken);
            var contents = history
                .Select(message => new
                {
                    role = message.Role,
                    parts = new[] { new { text = message.Content } }
                })
                .Append(new
                {
                    role = "user",
                    parts = new[] { new { text = $"BÁO CÁO DỮ LIỆU TỔNG HỢP TỪ DATABASE:\n{reportContext}\n\nCÂU HỎI CỦA ADMIN:\n{question}" } }
                })
                .ToArray();

            var payload = new
            {
                systemInstruction = new
                {
                    parts = new[]
                    {
                        new
                        {
                            text = "Bạn là trợ lý phân tích vận hành cho quản trị viên website khóa học. " +
                                "Chỉ dùng dữ liệu tổng hợp trong báo cáo hệ thống mới nhất để trả lời; lịch sử hội thoại chỉ dùng để hiểu câu hỏi tiếp nối, không xem là nguồn dữ liệu. " +
                                "Nếu cần dữ liệu không có trong báo cáo, hãy nói rõ. Nếu người dùng nêu tháng nhưng không nêu năm, dùng tháng gần nhất có trong báo cáo và ghi rõ năm. " +
                                "Không suy đoán, không tiết lộ thông tin cá nhân và không thực hiện thao tác thay đổi dữ liệu. " +
                                "Áp dụng luật quản trị sau nếu không mâu thuẫn với các giới hạn bảo mật và tính chính xác ở trên:\n" +
                                adminRules + "\n" +
                                "Trả lời ngắn gọn, rõ ý bằng tiếng Việt."
                        }
                    }
                },
                contents,
                generationConfig = new
                {
                    temperature = 0.2,
                    maxOutputTokens = 400
                }
            };

            try
            {
                return await GenerateContentAsync(model, apiKey, payload, cancellationToken);
            }
            catch (HttpRequestException exception) when (
                exception.StatusCode == HttpStatusCode.ServiceUnavailable &&
                !string.Equals(model, fallbackModel, StringComparison.Ordinal))
            {
                return await GenerateWithFallbackAsync(
                    fallbackModel,
                    apiKey,
                    payload,
                    cancellationToken);
            }
            catch (TaskCanceledException) when (
                !cancellationToken.IsCancellationRequested &&
                !string.Equals(model, fallbackModel, StringComparison.Ordinal))
            {
                return await GenerateWithFallbackAsync(
                    fallbackModel,
                    apiKey,
                    payload,
                    cancellationToken);
            }
        }

        private async Task<string> GenerateWithFallbackAsync(
            string fallbackModel,
            string apiKey,
            object payload,
            CancellationToken cancellationToken)
        {
            var fallbackAnswer = await GenerateContentAsync(
                fallbackModel,
                apiKey,
                payload,
                cancellationToken);
            return $"Model chính đang bận; câu trả lời dùng model dự phòng:\n\n{fallbackAnswer}";
        }

        private async Task<string> GenerateContentAsync(
            string model,
            string apiKey,
            object payload,
            CancellationToken cancellationToken)
        {
            var requestUri =
                $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent";
            using var request = new HttpRequestMessage(HttpMethod.Post, requestUri);
            request.Headers.Add("x-goog-api-key", apiKey);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));
            using var response = await _httpClient.SendAsync(request, timeoutCts.Token);
            var responseBody = await response.Content.ReadAsStringAsync(timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                var message = GetProviderErrorMessage(responseBody)
                    ?? $"Gemini API trả về HTTP {(int)response.StatusCode}.";
                throw new HttpRequestException(
                    $"Gemini không thể trả lời: {message}",
                    null,
                    response.StatusCode);
            }

            using var result = JsonDocument.Parse(responseBody);
            if (!result.RootElement.TryGetProperty("candidates", out var candidates) ||
                candidates.ValueKind != JsonValueKind.Array ||
                candidates.GetArrayLength() == 0 ||
                !candidates[0].TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException(
                    "Gemini chưa tạo được câu trả lời. Hãy thử diễn đạt câu hỏi ngắn gọn hơn.");
            }

            var answer = string.Join(
                Environment.NewLine,
                parts.EnumerateArray()
                    .Where(part => part.TryGetProperty("text", out var text) &&
                        text.ValueKind == JsonValueKind.String)
                    .Select(part => part.GetProperty("text").GetString())
                    .Where(text => !string.IsNullOrWhiteSpace(text)));

            return string.IsNullOrWhiteSpace(answer)
                ? throw new InvalidOperationException(
                    "Gemini trả về câu trả lời trống. Hãy thử lại với câu hỏi khác.")
                : answer;
        }

        private static string? GetProviderErrorMessage(string responseBody)
        {
            try
            {
                using var errorDocument = JsonDocument.Parse(responseBody);
                if (errorDocument.RootElement.TryGetProperty("error", out var error) &&
                    error.TryGetProperty("message", out var message) &&
                    message.ValueKind == JsonValueKind.String)
                {
                    return message.GetString();
                }
            }
            catch (JsonException)
            {
                return null;
            }

            return null;
        }
    }
}
