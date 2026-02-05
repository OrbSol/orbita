namespace Orbita.Core.Entities;

public class UserLevel
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public ulong DiscordUserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public long XP { get; set; }
    public int Level { get; set; }
    public DateTime LastXpGrant { get; set; }
    public DateTime CreatedAt { get; set; }

    public Tenant Tenant { get; set; } = null!;
}
