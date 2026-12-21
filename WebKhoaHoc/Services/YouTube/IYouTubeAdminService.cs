using WebKhoaHoc.Models.ViewModels;

namespace WebKhoaHoc.Services
{
    public sealed record YouTubeConnectionSummary(
        string ChannelId,
        string ChannelTitle,
        bool AutoReplyEnabled,
        DateTime? AutoReplyStartedAtUtc);

    public sealed record YouTubeVideoListPage(
        IReadOnlyList<YouTubeVideoViewModel> Videos,
        string? NextPageToken);

    public sealed record YouTubeCommentListPage(
        IReadOnlyList<YouTubeCommentViewModel> Comments,
        string? NextPageToken);

    public interface IYouTubeAdminService
    {
        bool IsConfigured { get; }
        bool IsGeminiConfigured { get; }
        Task<YouTubeConnectionSummary?> GetConnectionAsync(CancellationToken cancellationToken = default);
        string CreateAuthorizationUrl(string userId);
        Task CompleteAuthorizationAsync(
            string code,
            string state,
            string userId,
            CancellationToken cancellationToken = default);
        Task DisconnectAsync(CancellationToken cancellationToken = default);
        Task<string> UploadVideoAsync(
            string title,
            string description,
            string privacyStatus,
            Stream videoStream,
            long videoLength,
            string contentType,
            CancellationToken cancellationToken = default);
        Task SetAutoReplyEnabledAsync(bool enabled, CancellationToken cancellationToken = default);
        Task<int> GetAutoRepliesTodayAsync(CancellationToken cancellationToken = default);
        Task<YouTubeVideoListPage> GetVideosAsync(
            string? pageToken,
            CancellationToken cancellationToken = default);
        Task<YouTubeCommentListPage> GetCommentsAsync(
            string? pageToken,
            CancellationToken cancellationToken = default);
        Task ProcessAutoRepliesAsync(CancellationToken cancellationToken = default);
    }

    public sealed record YouTubeGeminiReplyDecision(bool ShouldReply, string Reply, string Reason);

    public interface IYouTubeGeminiReplyService
    {
        bool IsConfigured { get; }
        Task<YouTubeGeminiReplyDecision> GenerateAsync(
            string comment,
            string courseContext,
            string adminRules,
            CancellationToken cancellationToken = default);
    }
}
