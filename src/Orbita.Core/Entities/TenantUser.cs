namespace Orbita.Core.Entities;

public class TenantUser
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public ulong DiscordUserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public bool IsOwner { get; set; }
    public bool IsAdmin { get; set; }
    public DateTime JoinedAt { get; set; }

    public Tenant Tenant { get; set; } = null!;
}
