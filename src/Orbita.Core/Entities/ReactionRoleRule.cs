namespace Orbita.Core.Entities;

public class ReactionRoleRule
{
    public int Id { get; set; }
    public int GuildSettingsId { get; set; }
    public ulong MessageId { get; set; }
    public string EmojiName { get; set; } = string.Empty;
    public ulong RoleId { get; set; }

    public GuildSettings GuildSettings { get; set; } = null!;
}
