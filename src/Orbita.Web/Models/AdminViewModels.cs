using Orbita.Core.Enums;

namespace Orbita.Web.Models;

public class AdminIndexViewModel
{
    public int TotalTenants { get; set; }
    public int ActiveTenants { get; set; }
    public decimal MonthlyRecurringRevenue { get; set; }
    public int TranslationsToday { get; set; }
    public int ErrorsToday { get; set; }
}

public class AdminGuildsViewModel
{
    public List<AdminGuildRow> Guilds { get; set; } = [];
    public int Page { get; set; }
    public int TotalPages { get; set; }
}

public class AdminGuildRow
{
    public int TenantId { get; set; }
    public string GuildName { get; set; } = "";
    public ulong DiscordGuildId { get; set; }
    public bool IsActive { get; set; }
    public string PlanName { get; set; } = "Free";
    public PlanTier PlanTier { get; set; }
    public int TranslationsThisMonth { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminGuildDetailViewModel
{
    public int TenantId { get; set; }
    public string GuildName { get; set; } = "";
    public ulong DiscordGuildId { get; set; }
    public bool IsActive { get; set; }
    public string PlanName { get; set; } = "Free";
    public long CharactersUsed { get; set; }
    public long CharactersRemaining { get; set; }
    public long TotalCredits { get; set; }
    public List<AdminAuditEntry> RecentAudit { get; set; } = [];
    public List<AdminErrorEntry> RecentErrors { get; set; } = [];
}

public class AdminAuditEntry
{
    public AuditAction Action { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminErrorEntry
{
    public string Source { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class AdminRevenueViewModel
{
    public List<AdminRevenueMonth> Months { get; set; } = [];
    public decimal TotalSubscriptionRevenue { get; set; }
    public decimal TotalCreditRevenue { get; set; }
}

public class AdminRevenueMonth
{
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal SubscriptionRevenue { get; set; }
    public decimal CreditRevenue { get; set; }
    public decimal Total => SubscriptionRevenue + CreditRevenue;
}
