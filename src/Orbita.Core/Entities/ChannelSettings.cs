namespace Orbita.Core.Entities;

public class ChannelSettings
{
    public int Id { get; set; }
    public int GuildSettingsId { get; set; }
    public ulong DiscordChannelId { get; set; }
    public bool TranslationEnabled { get; set; }
    public bool IsExcluded { get; set; }

    public GuildSettings GuildSettings { get; set; } = null!;
}
