using Orbita.Core.Enums;

namespace Orbita.Core.Entities;

public class GuildSettings
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public ulong DiscordGuildId { get; set; }
    public string DefaultLanguageCode { get; set; } = "en";
    public TranslationProvider PreferredProvider { get; set; }
    public bool TranslationEnabled { get; set; }
    public bool ReactionRolesEnabled { get; set; }
    public bool UseThreadReplies { get; set; }
    public bool UseEmbedMode { get; set; }
    public ulong? LogChannelId { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Welcome/Leave
    public ulong? WelcomeChannelId { get; set; }
    public string? WelcomeMessage { get; set; }
    public string? LeaveMessage { get; set; }
    public bool WelcomeEmbedEnabled { get; set; }

    // Starboard
    public ulong? StarboardChannelId { get; set; }
    public int StarboardThreshold { get; set; } = 3;
    public string StarboardEmoji { get; set; } = "\u2b50";

    // Auto-Mod
    public bool AutoModEnabled { get; set; }

    // Leveling
    public bool LevelingEnabled { get; set; }
    public ulong? LevelUpChannelId { get; set; }
    public int XpPerMessage { get; set; } = 20;
    public int XpCooldownSeconds { get; set; } = 60;

    // Custom Commands
    public bool CustomCommandsEnabled { get; set; }
    public string CommandPrefix { get; set; } = "!";

    public Tenant Tenant { get; set; } = null!;
    public ICollection<ChannelSettings> ChannelSettings { get; set; } = [];
    public ICollection<ReactionRoleRule> ReactionRoleRules { get; set; } = [];
    public ICollection<AllowedAssignableRole> AllowedAssignableRoles { get; set; } = [];
    public ICollection<StarboardEntry> StarboardEntries { get; set; } = [];
    public ICollection<AutoModRule> AutoModRules { get; set; } = [];
    public ICollection<LevelReward> LevelRewards { get; set; } = [];
    public ICollection<CustomCommand> CustomCommands { get; set; } = [];
}
