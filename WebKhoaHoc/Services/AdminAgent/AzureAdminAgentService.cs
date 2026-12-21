using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WebKhoaHoc.Areas.Admin.Models;

namespace WebKhoaHoc.Services
{
    public class AzureAdminAgentService : IAdminAgentService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public AzureAdminAgentService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<string> AskAsync(
            string question,
            string reportContext,
            IReadOnlyList<AdminAgentChatMessage> history,
            CancellationToken cancellationToken = default)
        {
            var settings = _configuration.GetSection("AzureOpenAI");
            var endpoint = settings["Endpoint"]?.TrimEnd('/');
            var apiKey = settings["ApiKey"];
            var deployment = settings["Deployment"];
            var apiVersion = settings["ApiVersion"] ?? "2024-10-21";

            if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(deployment))
            {
                return "Agent chưa được cấu hình Azure OpenAI. Vui lòng thêm AzureOpenAI:Endpoint, ApiKey và Deployment vào User Secrets hoặc biến môi trường.";
            }

            var requestUri = $"{endpoint}/openai/deployments/{Uri.EscapeDataString(deployment)}/chat/completions?api-version={Uri.EscapeDataString(apiVersion)}";
            var payload = new
            {
                messages = new object[]
                {
                    new { role = "system", content = "Bạn là trợ lý vận hành cho quản trị viên website khóa học. Chỉ trả lời dựa trên báo cáo được cung cấp, không tự suy đoán số liệu. Không thực hiện thao tác thay đổi dữ liệu. Trả lời ngắn gọn bằng tiếng Việt." },
                    new { role = "user", content = $"BÁO CÁO HỆ THỐNG:\n{reportContext}\n\nCÂU HỎI CỦA ADMIN:\n{question}" }
                },
                temperature = 0.2,
                max_tokens = 700
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, requestUri);
            request.Headers.Add("api-key", apiKey);
            request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return "Không thể gọi Azure OpenAI lúc này. Admin vẫn có thể xem số liệu trực tiếp trên Dashboard.";
            }

            using var json = JsonDocument.Parse(responseBody);
            return json.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()
                ?? "Agent không có câu trả lời.";
        }
    }
}
