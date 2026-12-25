using WebKhoaHoc.Models.Api;

namespace WebKhoaHoc.Services;

public interface IMobileSupportService
{
    Task<MobileSupportConversationResponse?> GetOrCreateConversationAsync(
        string userId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<MobileSupportMessageResponse>?> GetMessagesAsync(
        string userId,
        int conversationId,
        int? afterId,
        CancellationToken cancellationToken);

    Task<MobileSupportMessageResponse?> SendMessageAsync(
        string userId,
        int conversationId,
        string content,
        CancellationToken cancellationToken);

    Task<MobileBugReportResponse> CreateBugReportAsync(
        string userId,
        CreateMobileBugReportRequest request,
        CancellationToken cancellationToken);
}
