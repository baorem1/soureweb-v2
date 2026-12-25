using Microsoft.Extensions.Configuration;
using PayOS;
using PayOS.Models;
using PayOS.Models.V2.PaymentRequests;
using PayOS.Models.Webhooks;

namespace WebKhoaHoc.Services;

public sealed class PayOSService
{
    private readonly IConfiguration _configuration;

    public PayOSService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<string> CreatePaymentLinkAsync(
        long orderCode,
        int amount,
        string description,
        string returnUrl,
        string cancelUrl,
        CancellationToken cancellationToken)
    {
        using var client = CreateClient();
        var response = await client.PaymentRequests.CreateAsync(
            new CreatePaymentLinkRequest
            {
                OrderCode = orderCode,
                Amount = amount,
                Description = description,
                ReturnUrl = returnUrl,
                CancelUrl = cancelUrl,
                ExpiredAt = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds()
            },
            new RequestOptions<CreatePaymentLinkRequest>
            {
                CancellationToken = cancellationToken
            });

        if (string.IsNullOrWhiteSpace(response.CheckoutUrl))
            throw new InvalidOperationException("PayOS không trả về đường dẫn thanh toán.");

        return response.CheckoutUrl;
    }

    public async Task<bool> CancelPaymentLinkIfUnpaidAsync(long orderCode, CancellationToken cancellationToken)
    {
        using var client = CreateClient();
        var link = await client.PaymentRequests.GetAsync(
            orderCode,
            new RequestOptions { CancellationToken = cancellationToken });

        if (IsPaymentLinkClosedWithoutPayment(link.Status))
            return true;
        if (!string.Equals(link.Status.ToString(), "PENDING", StringComparison.OrdinalIgnoreCase))
            return false;

        var cancelledLink = await client.PaymentRequests.CancelAsync(
            orderCode,
            "Đơn hàng quá hạn thanh toán",
            new RequestOptions<CancelPaymentLinkRequest> { CancellationToken = cancellationToken });

        return IsPaymentLinkClosedWithoutPayment(cancelledLink.Status);
    }

    public async Task<WebhookData> VerifyWebhookAsync(string rawBody)
    {
        using var client = CreateClient();
        return await client.Webhooks.VerifyAsync(rawBody);
    }

    public async Task ConfirmWebhookAsync(string webhookUrl, CancellationToken cancellationToken)
    {
        using var client = CreateClient();
        await client.Webhooks.ConfirmAsync(
            webhookUrl,
            new RequestOptions<ConfirmWebhookRequest>
            {
                CancellationToken = cancellationToken
            });
    }

    public void ValidateConfiguration()
    {
        _ = GetCredentials();
    }

    private PayOSClient CreateClient()
    {
        var credentials = GetCredentials();
        return new PayOSClient(new PayOSOptions
        {
            ClientId = credentials.ClientId,
            ApiKey = credentials.ApiKey,
            ChecksumKey = credentials.ChecksumKey
        });
    }

    private (string ClientId, string ApiKey, string ChecksumKey) GetCredentials()
    {
        var clientId = _configuration["PayOS:ClientId"];
        var apiKey = _configuration["PayOS:ApiKey"];
        var checksumKey = _configuration["PayOS:ChecksumKey"];

        if (string.IsNullOrWhiteSpace(clientId) ||
            string.IsNullOrWhiteSpace(apiKey) ||
            string.IsNullOrWhiteSpace(checksumKey))
        {
            throw new InvalidOperationException(
                "Thiếu cấu hình PayOS:ClientId, PayOS:ApiKey hoặc PayOS:ChecksumKey trong User Secrets/biến môi trường.");
        }

        return (clientId, apiKey, checksumKey);
    }

    private static bool IsPaymentLinkClosedWithoutPayment(object status)
    {
        var value = status.ToString();
        return string.Equals(value, "CANCELLED", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "CANCELED", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "EXPIRED", StringComparison.OrdinalIgnoreCase);
    }
}
