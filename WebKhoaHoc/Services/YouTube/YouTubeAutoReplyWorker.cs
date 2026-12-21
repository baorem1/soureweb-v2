namespace WebKhoaHoc.Services
{
    public sealed class YouTubeAutoReplyWorker : BackgroundService
    {
        private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(3);
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<YouTubeAutoReplyWorker> _logger;

        public YouTubeAutoReplyWorker(
            IServiceScopeFactory scopeFactory,
            ILogger<YouTubeAutoReplyWorker> logger)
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
                    using var scope = _scopeFactory.CreateScope();
                    var service = scope.ServiceProvider.GetRequiredService<IYouTubeAdminService>();
                    await service.ProcessAutoRepliesAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "YouTube auto-reply polling failed.");
                }

                await Task.Delay(PollInterval, stoppingToken);
            }
        }
    }
}
