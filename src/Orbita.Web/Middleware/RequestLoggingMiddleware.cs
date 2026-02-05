using System.Diagnostics;

namespace Orbita.Web.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        finally
        {
            sw.Stop();

            var tenantId = context.Session.GetString("TenantId") ?? "-";
            var userId = context.User.FindFirst("discord_user_id")?.Value ?? "-";

            _logger.LogInformation(
                "{Method} {Path} -> {StatusCode} ({ElapsedMs}ms) [Tenant:{TenantId} User:{UserId}]",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                sw.ElapsedMilliseconds,
                tenantId,
                userId);
        }
    }
}
