namespace Orbita.Web.Models;

public class LevelingViewModel
{
    public string GuildName { get; set; } = string.Empty;
    public bool LevelingEnabled { get; set; }
    public ulong? LevelUpChannelId { get; set; }
    public int XpPerMessage { get; set; } = 20;
    public int XpCooldownSeconds { get; set; } = 60;
    public List<LevelRewardEntry> Rewards { get; set; } = [];
    public List<LeaderboardEntry> Leaderboard { get; set; } = [];

    // New reward form fields
    public int NewRewardLevel { get; set; }
    public ulong? NewRewardRoleId { get; set; }
    public string? NewRewardRoleName { get; set; }
}

public class LevelRewardEntry
{
    public int Id { get; set; }
    public int Level { get; set; }
    public ulong RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
}

public class LeaderboardEntry
{
    public string Username { get; set; } = string.Empty;
    public int Level { get; set; }
    public long XP { get; set; }
    public int Rank { get; set; }
}
