using Orbita.Core.Enums;

namespace Orbita.Web.Models;

public class AuditLogEntry
{
    public long Id { get; set; }
    public AuditAction Action { get; set; }
    public ulong? DiscordUserId { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
}
