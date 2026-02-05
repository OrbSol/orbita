namespace Orbita.Core.Interfaces;

public interface IErrorLogService
{
    Task LogErrorAsync(string source, string message, string? stackTrace = null, string? context = null, int? tenantId = null);
}
