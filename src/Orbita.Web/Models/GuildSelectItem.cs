namespace Orbita.Web.Models;

public class GuildSelectItem
{
    public int TenantId { get; set; }
    public string GuildName { get; set; } = string.Empty;
    public string? GuildIconUrl { get; set; }
    public bool IsOwner { get; set; }
}
