using System.Security.Claims;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Services.Logging;

public sealed class WebAuditLogWriter
{
    private readonly AppDbContext _dbContext;

    public WebAuditLogWriter(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task RecordAsync(
        HttpContext httpContext,
        string eventType,
        string? actorUserId = null,
        string? actorName = null,
        int? statusCode = null,
        CancellationToken cancellationToken = default)
    {
        var path = httpContext.Request.Path.Value ?? "/";
        var userAgent = httpContext.Request.Headers.UserAgent.ToString();

        _dbContext.WebAuditLogs.Add(new WebAuditLog
        {
            OccurredAtUtc = DateTime.UtcNow,
            EventType = LimitRequired(eventType, 64),
            ActorUserId = LimitOptional(actorUserId ?? httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), 450),
            ActorName = LimitOptional(actorName ?? httpContext.User.Identity?.Name, 256),
            HttpMethod = LimitRequired(httpContext.Request.Method, 10),
            Path = LimitRequired(path, 512),
            StatusCode = statusCode ?? httpContext.Response.StatusCode,
            IpAddress = LimitOptional(httpContext.Connection.RemoteIpAddress?.ToString(), 45),
            UserAgent = LimitOptional(userAgent, 512),
            TraceId = LimitRequired(httpContext.TraceIdentifier, 64)
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string LimitRequired(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength];
    }

    private static string? LimitOptional(string? value, int maxLength)
    {
        if (value is null)
            return null;

        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
