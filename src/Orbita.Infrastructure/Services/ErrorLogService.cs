using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Orbita.Core.Entities;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure.Data;

namespace Orbita.Infrastructure.Services;

public class ErrorLogService : IErrorLogService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ErrorLogService> _logger;

    public ErrorLogService(IServiceProvider serviceProvider, ILogger<ErrorLogService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task LogErrorAsync(string source, string message, string? stackTrace = null, string? context = null, int? tenantId = null)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OrbitaDbContext>();

            db.ErrorLogs.Add(new ErrorLog
            {
                TenantId = tenantId,
                Source = source,
                Message = message,
                StackTrace = stackTrace,
                Context = context,
                CreatedAt = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write error log entry for source '{Source}'.", source);
        }
    }
}
