using System.Text.Json;

namespace WebKhoaHoc.Services
{
    public interface IFacebookMessengerService
    {
        Task SendTextAsync(string recipientId, string text, CancellationToken cancellationToken);
    }

    public sealed class FacebookMessengerService : IFacebookMessengerService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public FacebookMessengerService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task SendTextAsync(string recipientId, string text, CancellationToken cancellationToken)
        {
            var pageId = _configuration["FacebookMessenger:PageId"];
            var accessToken = _configuration["FacebookMessenger:PageAccessToken"];
            var graphApiVersion = _configuration["FacebookMessenger:GraphApiVersion"];
            if (string.IsNullOrWhiteSpace(pageId) || string.IsNullOrWhiteSpace(accessToken) ||
                string.IsNullOrWhiteSpace(graphApiVersion))
                throw new InvalidOperationException("Thiếu cấu hình Facebook Messenger PageId, PageAccessToken hoặc GraphApiVersion.");
            if (string.IsNullOrWhiteSpace(recipientId) || string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("Người nhận và nội dung tin nhắn không được để trống.");

            var endpoint = $"https://graph.facebook.com/{Uri.EscapeDataString(graphApiVersion)}/{Uri.EscapeDataString(pageId)}/messages";
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["recipient"] = JsonSerializer.Serialize(new { id = recipientId }),
                    ["messaging_type"] = "RESPONSE",
                    ["message"] = JsonSerializer.Serialize(new { text }),
                    ["access_token"] = accessToken
                })
            };

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new HttpRequestException($"Messenger Send API trả về HTTP {(int)response.StatusCode}: {responseBody}");
            }

            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var result = await JsonDocument.ParseAsync(responseStream, cancellationToken: cancellationToken);
            if (!result.RootElement.TryGetProperty("message_id", out _))
                throw new InvalidOperationException("Messenger Send API không xác nhận message_id.");
        }
    }
}
