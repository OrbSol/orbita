using Orbita.Core.Enums;

namespace Orbita.Core.Entities;

public class AutoModRule
{
    public int Id { get; set; }
    public int GuildSettingsId { get; set; }
    public string Pattern { get; set; } = string.Empty;
    public bool IsRegex { get; set; }
    public AutoModAction Action { get; set; }
    public string? Reason { get; set; }
    public bool IsEnabled { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public GuildSettings GuildSettings { get; set; } = null!;
}
