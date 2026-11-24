using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Services
{
    public sealed class FacebookPagePostPublisher : BackgroundService
    {
        private const int MaxAttempts = 5;
        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<FacebookPagePostPublisher> _logger;

        public FacebookPagePostPublisher(
            IServiceScopeFactory scopeFactory,
            ILogger<FacebookPagePostPublisher> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var processed = await ProcessOneAsync(stoppingToken);
                    if (!processed)
                    {
                        await Task.Delay(PollInterval, stoppingToken);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Facebook Page post queue processing failed.");
                    await Task.Delay(PollInterval, stoppingToken);
                }
            }
        }

        private async Task<bool> ProcessOneAsync(CancellationToken cancellationToken)
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var postService = scope.ServiceProvider.GetRequiredService<IFacebookPagePostService>();
            var graduationImageComposer = scope.ServiceProvider.GetRequiredService<IGraduationImageComposer>();
            var now = DateTime.Now;

            await RecoverStalePostsAsync(context, now, cancellationToken);

            var postId = await context.FacebookPagePosts
                .Where(post => post.Status == FacebookPagePostStatus.PendingPublish &&
                    post.NextAttemptAt <= now)
                .OrderBy(post => post.CreatedAt)
                .Select(post => post.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (postId == 0)
            {
                return false;
            }

            var claimed = await context.FacebookPagePosts
                .Where(post => post.Id == postId &&
                    post.Status == FacebookPagePostStatus.PendingPublish &&
                    post.NextAttemptAt <= now)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(post => post.Status, FacebookPagePostStatus.Publishing)
                    .SetProperty(post => post.PublishAttempts, post => post.PublishAttempts + 1)
                    .SetProperty(post => post.PublishingStartedAt, now)
                    .SetProperty(post => post.LastError, (string?)null), cancellationToken);
            if (claimed == 0)
            {
                return true;
            }

            var post = await context.FacebookPagePosts
                .AsNoTracking()
                .FirstAsync(item => item.Id == postId, cancellationToken);

            try
            {
                if (post.StudentUserId != null)
                {
                    var stillConsented = await context.ApplicationUsers
                        .AsNoTracking()
                        .Where(user => user.Id == post.StudentUserId)
                        .Select(user => user.DongYCongKhaiTotNghiep)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (!stillConsented)
                    {
                        var anonymousMessage = string.IsNullOrWhiteSpace(post.AnonymousMessage)
                            ? "🎓 Chúc mừng một học viên đã hoàn thành khóa học!"
                            : post.AnonymousMessage;
                        var anonymized = await context.FacebookPagePosts
                            .Where(item =>
                                item.Id == postId &&
                                item.Status == FacebookPagePostStatus.Publishing)
                            .ExecuteUpdateAsync(setters => setters
                                .SetProperty(item => item.Message, anonymousMessage)
                                .SetProperty(item => item.ImageUrl, (string?)null)
                                .SetProperty(item => item.StudentUserId, (string?)null)
                                .SetProperty(item => item.AnonymousMessage, (string?)null), cancellationToken);

                        if (anonymized == 0)
                        {
                            return true;
                        }

                        await graduationImageComposer.DeleteAsync(post.ImageUrl);
                        post.Message = anonymousMessage;
                        post.ImageUrl = null;
                    }
                }

                if (post.StudentUserId != null &&
                    !string.IsNullOrWhiteSpace(post.ImageUrl) &&
                    !IsGraduationImage(post.ImageUrl))
                {
                    var imageUrl = await graduationImageComposer.CreateAsync(post.ImageUrl, cancellationToken);
                    int updated;
                    try
                    {
                        updated = await context.FacebookPagePosts
                            .Where(item => item.Id == postId && item.Status == FacebookPagePostStatus.Publishing)
                            .ExecuteUpdateAsync(setters => setters
                                .SetProperty(item => item.ImageUrl, imageUrl), cancellationToken);
                    }
                    catch
                    {
                        await graduationImageComposer.DeleteAsync(imageUrl);
                        throw;
                    }

                    if (updated == 0)
                    {
                        await graduationImageComposer.DeleteAsync(imageUrl);
                        return true;
                    }

                    post.ImageUrl = imageUrl;
                }

                var facebookPostId = await postService.PublishAsync(post, cancellationToken);
                await context.FacebookPagePosts
                    .Where(item => item.Id == postId && item.Status == FacebookPagePostStatus.Publishing)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(item => item.Status, FacebookPagePostStatus.Published)
                        .SetProperty(item => item.FacebookPostId, facebookPostId)
                        .SetProperty(item => item.PublishedAt, DateTime.Now)
                        .SetProperty(item => item.PublishingStartedAt, (DateTime?)null)
                        .SetProperty(item => item.StudentUserId, (string?)null)
                        .SetProperty(item => item.AnonymousMessage, (string?)null)
                        .SetProperty(item => item.ImageUrl, (string?)null), cancellationToken);
                await graduationImageComposer.DeleteAsync(post.ImageUrl);

                _logger.LogInformation(
                    "Published Facebook Page post {PostId} as {FacebookPostId}.",
                    postId,
                    facebookPostId);
            }
            catch (Exception exception) when (
                exception is HttpRequestException ||
                exception is InvalidOperationException ||
                exception is IOException ||
                exception is TaskCanceledException ||
                exception is JsonException)
            {
                var failedPermanently = post.PublishAttempts >= MaxAttempts;
                var retryDelayMinutes = Math.Min(60, Math.Pow(2, post.PublishAttempts - 1));
                var error = exception.Message.Length > 2000
                    ? exception.Message[..2000]
                    : exception.Message;

                await context.FacebookPagePosts
                    .Where(item => item.Id == postId && item.Status == FacebookPagePostStatus.Publishing)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(
                            item => item.Status,
                            failedPermanently
                                ? FacebookPagePostStatus.Failed
                                : FacebookPagePostStatus.PendingPublish)
                        .SetProperty(
                            item => item.NextAttemptAt,
                            DateTime.Now.AddMinutes(retryDelayMinutes))
                        .SetProperty(item => item.PublishingStartedAt, (DateTime?)null)
                        .SetProperty(item => item.LastError, error), cancellationToken);

                _logger.LogWarning(
                    exception,
                    "Facebook Page post {PostId} failed on attempt {Attempt}/{MaxAttempts}.",
                    postId,
                    post.PublishAttempts,
                    MaxAttempts);
            }

            return true;
        }

        private static bool IsGraduationImage(string imageUrl)
        {
            var path = Uri.TryCreate(imageUrl, UriKind.Absolute, out var uri)
                ? uri.AbsolutePath
                : imageUrl;
            return path.StartsWith("/uploads/facebook-graduation/", StringComparison.OrdinalIgnoreCase);
        }

        private static Task<int> RecoverStalePostsAsync(
            AppDbContext context,
            DateTime now,
            CancellationToken cancellationToken)
        {
            var staleBefore = now.AddMinutes(-2);
            return context.FacebookPagePosts
                .Where(post => post.Status == FacebookPagePostStatus.Publishing &&
                    (post.PublishingStartedAt == null || post.PublishingStartedAt < staleBefore))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        post => post.Status,
                        post => post.PublishAttempts >= MaxAttempts
                            ? FacebookPagePostStatus.Failed
                            : FacebookPagePostStatus.PendingPublish)
                    .SetProperty(post => post.NextAttemptAt, now)
                    .SetProperty(post => post.PublishingStartedAt, (DateTime?)null)
                    .SetProperty(post => post.LastError, "Đã tự đưa bài đăng bị gián đoạn trở lại hàng đợi."),
                    cancellationToken);
        }
    }
}
