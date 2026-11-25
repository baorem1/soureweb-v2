using System;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Microsoft.Extensions.Configuration;

namespace WebKhoaHoc.Services
{
    public class MoMoService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _config;

        public MoMoService(HttpClient httpClient, IConfiguration config)
        {
            _httpClient = httpClient;
            _config = config;
        }
        // Hàm xác minh chữ ký IPN từ MoMo
        public bool VerifySignature(string signature, string rawData)
        {
            var secretKey = _config["MoMo:SecretKey"];
            if (string.IsNullOrWhiteSpace(secretKey) || string.IsNullOrWhiteSpace(signature)) return false;

            var computedSignature = ComputeHmacSha256(rawData, secretKey);
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computedSignature),
                Encoding.UTF8.GetBytes(signature));
        }
        public async Task<string> CreatePaymentUrl(string orderId, string orderInfo, long amount, string returnUrl, string notifyUrl)
        {
            var requestId = Guid.NewGuid().ToString();
            var requestType = "captureWallet";
            var extraData = "";

            var endpoint = _config["MoMo:Endpoint"];
            var partnerCode = _config["MoMo:PartnerCode"];
            var accessKey = _config["MoMo:AccessKey"];
            var secretKey = _config["MoMo:SecretKey"];

            if (string.IsNullOrWhiteSpace(endpoint) ||
                string.IsNullOrWhiteSpace(partnerCode) ||
                string.IsNullOrWhiteSpace(accessKey) ||
                string.IsNullOrWhiteSpace(secretKey))
            {
                throw new InvalidOperationException("Chưa cấu hình thông tin thanh toán MoMo trong User Secrets hoặc biến môi trường.");
            }

            // Cấu trúc rawSignature phải chuẩn từng ký tự
            var rawSignature = $"accessKey={accessKey}&amount={amount}&extraData={extraData}&ipnUrl={notifyUrl}&orderId={orderId}&orderInfo={orderInfo}&partnerCode={partnerCode}&redirectUrl={returnUrl}&requestId={requestId}&requestType={requestType}";

            var signature = ComputeHmacSha256(rawSignature, secretKey);

            var requestData = new
            {
                partnerCode = partnerCode,
                partnerName = "EduTech",
                storeId = "EduTechStore",
                requestId = requestId,
                amount = amount,
                orderId = orderId,
                orderInfo = orderInfo,
                redirectUrl = returnUrl,
                ipnUrl = notifyUrl,
                lang = "vi",
                requestType = requestType,
                autoCapture = true,
                extraData = extraData,
                signature = signature
            };

            var jsonRequest = JsonConvert.SerializeObject(requestData);
            var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(endpoint, content);
            var responseString = await response.Content.ReadAsStringAsync();
            var responseData = JsonConvert.DeserializeObject<dynamic>(responseString);

            if (responseData != null && responseData.payUrl != null)
            {
                return responseData.payUrl.ToString();
            }

            // BẮT LỖI CHI TIẾT TỪ MOMO
            if (responseData != null && responseData.message != null)
            {
                throw new Exception($"MoMo báo lỗi: {responseData.message} (Mã lỗi: {responseData.resultCode})");
            }
            throw new Exception($"Lỗi không xác định từ MoMo: {responseString}");
        }

        private string ComputeHmacSha256(string message, string secretKey)
        {
            var keyBytes = Encoding.UTF8.GetBytes(secretKey);
            var messageBytes = Encoding.UTF8.GetBytes(message);

            using (var hmac = new HMACSHA256(keyBytes))
            {
                var hashBytes = hmac.ComputeHash(messageBytes);
                var hashString = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
                return hashString;
            }
        }
    }
}