namespace Orbita.Web.Models;

public class StarboardSettingsViewModel
{
    public string GuildName { get; set; } = string.Empty;
    public ulong? StarboardChannelId { get; set; }
    public int StarboardThreshold { get; set; } = 3;
    public string StarboardEmoji { get; set; } = "\u2b50";
}
