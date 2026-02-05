namespace Orbita.Core.Entities;

public class AllowedAssignableRole
{
    public int Id { get; set; }
    public int GuildSettingsId { get; set; }
    public ulong RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;

    public GuildSettings GuildSettings { get; set; } = null!;
}
