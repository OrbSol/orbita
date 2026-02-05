namespace Orbita.Web.Models;

public class ChannelSettingViewModel
{
    public int Id { get; set; }
    public ulong DiscordChannelId { get; set; }
    public bool IsExcluded { get; set; }
}
