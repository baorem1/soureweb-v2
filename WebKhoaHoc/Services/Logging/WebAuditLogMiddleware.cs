using Microsoft.AspNetCore.Mvc;

namespace WebKhoaHoc.Services.Logging;

public sealed class WebAuditLogMiddleware : IMiddleware
{
    private readonly WebAuditLogWriter _auditLogWriter;
    private readonly ILogger<WebAuditLogMiddleware> _logger;

    public WebAuditLogMiddleware(
        WebAuditLogWriter auditLogWriter,
        ILogger<WebAuditLogMiddleware> logger)
    {
        _auditLogWriter = auditLogWriter;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var path = context.Request.Path;
        var isAdminPath = path.StartsWithSegments("/Admin", StringComparison.OrdinalIgnoreCase);
        var isApiEndpoint = context.GetEndpoint()?.Metadata.GetMetadata<ApiControllerAttribute>() is not null;
        var isWebhook = path.Value?.Contains("webhook", StringComparison.OrdinalIgnoreCase) == true;
        var isPasswordLogin = path.Equals("/Auth/Login", StringComparison.OrdinalIgnoreCase);
        if (isApiEndpoint || isWebhook || isPasswordLogin)
        {
            await next(context);
            return;
        }

        try
        {
            await next(context);
        }
        catch
        {
            if (!context.Response.HasStarted)
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;

            throw;
        }
        finally
        {
            var isMutation = HttpMethods.IsPost(context.Request.Method) ||
                HttpMethods.IsPut(context.Request.Method) ||
                HttpMethods.IsPatch(context.Request.Method) ||
                HttpMethods.IsDelete(context.Request.Method);
            var isAuthenticated = context.User.Identity?.IsAuthenticated == true;
            var location = context.Response.Headers.Location.ToString();
            var isDenied = context.Response.StatusCode is
                StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden ||
                (context.Response.StatusCode == StatusCodes.Status302Found &&
                 (isAdminPath && isMutation && !isAuthenticated ||
                  (isAdminPath && isAuthenticated &&
                   location.StartsWith("/Home/AccessDenied", StringComparison.OrdinalIgnoreCase))));

            if (isMutation || isDenied)
            {
                var eventType = isDenied
                    ? (isAdminPath ? "AdminAccessDenied" : "WebAccessDenied")
                    : (isAdminPath ? "AdminMutation" : "WebMutation");
                try
                {
                    await _auditLogWriter.RecordAsync(context, eventType);
                }
                catch (Exception exception)
                {
                    _logger.LogError(
                        exception,
                        "Could not persist web audit event {EventType} for {Method} {Path}.",
                        eventType,
                        context.Request.Method,
                        context.Request.Path);
                }
            }
        }
    }
}
