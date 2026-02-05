using Orbita.Core.Interfaces;

namespace Orbita.Web.Middleware;

public class ExceptionLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionLoggingMiddleware> _logger;

    public ExceptionLoggingMiddleware(RequestDelegate next, ILogger<ExceptionLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IErrorLogService errorLogService)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);

            int? tenantId = null;
            var tenantIdStr = context.Session.GetString("TenantId");
            if (int.TryParse(tenantIdStr, out var tid))
                tenantId = tid;

            await errorLogService.LogErrorAsync(
                source: $"{context.Request.Method} {context.Request.Path}",
                message: ex.Message,
                stackTrace: ex.StackTrace,
                context: $"User: {context.User.Identity?.Name ?? "anonymous"}",
                tenantId: tenantId);

            throw;
        }
    }
}
