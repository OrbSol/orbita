namespace Orbita.Core.Entities;

public class TranslationLog
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public ulong DiscordGuildId { get; set; }
    public ulong DiscordChannelId { get; set; }
    public ulong DiscordUserId { get; set; }
    public string SourceLanguage { get; set; } = string.Empty;
    public string TargetLanguage { get; set; } = string.Empty;
    public int CharacterCount { get; set; }
    public string ProviderUsed { get; set; } = string.Empty;
    public bool UsedCredits { get; set; }
    public int LatencyMs { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; }

    public Tenant Tenant { get; set; } = null!;
}
