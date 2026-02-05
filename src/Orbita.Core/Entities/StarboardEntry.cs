namespace Orbita.Core.Entities;

public class StarboardEntry
{
    public int Id { get; set; }
    public int GuildSettingsId { get; set; }
    public ulong OriginalMessageId { get; set; }
    public ulong StarboardMessageId { get; set; }
    public int StarCount { get; set; }
    public DateTime CreatedAt { get; set; }

    public GuildSettings GuildSettings { get; set; } = null!;
}
