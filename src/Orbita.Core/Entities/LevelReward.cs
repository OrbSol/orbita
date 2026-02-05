namespace Orbita.Core.Entities;

public class LevelReward
{
    public int Id { get; set; }
    public int GuildSettingsId { get; set; }
    public int Level { get; set; }
    public ulong RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public GuildSettings GuildSettings { get; set; } = null!;
}
