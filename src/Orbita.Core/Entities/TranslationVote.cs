namespace Orbita.Core.Entities;

public class TranslationVote
{
    public long Id { get; set; }
    public long TranslationLogId { get; set; }
    public ulong DiscordUserId { get; set; }
    public bool IsPositive { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public TranslationLog TranslationLog { get; set; } = null!;
}
