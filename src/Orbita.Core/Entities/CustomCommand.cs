namespace Orbita.Core.Entities;

public class CustomCommand
{
    public int Id { get; set; }
    public int GuildSettingsId { get; set; }
    public string Trigger { get; set; } = string.Empty;
    public string Response { get; set; } = string.Empty;
    public bool IsEmbed { get; set; }
    public ulong? RequiredRoleId { get; set; }
    public int UsageCount { get; set; }
    public DateTime CreatedAt { get; set; }

    public GuildSettings GuildSettings { get; set; } = null!;
}
