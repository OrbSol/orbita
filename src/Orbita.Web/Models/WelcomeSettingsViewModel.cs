namespace Orbita.Web.Models;

public class WelcomeSettingsViewModel
{
    public string GuildName { get; set; } = string.Empty;
    public ulong? WelcomeChannelId { get; set; }
    public string? WelcomeMessage { get; set; }
    public string? LeaveMessage { get; set; }
    public bool WelcomeEmbedEnabled { get; set; }
}
