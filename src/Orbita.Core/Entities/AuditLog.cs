using Orbita.Core.Enums;

namespace Orbita.Core.Entities;

public class AuditLog
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public ulong? DiscordUserId { get; set; }
    public AuditAction Action { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }

    public Tenant Tenant { get; set; } = null!;
}
