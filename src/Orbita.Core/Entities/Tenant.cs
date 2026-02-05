namespace Orbita.Core.Entities;

public class Tenant
{
    public int Id { get; set; }
    public ulong DiscordGuildId { get; set; }
    public string GuildName { get; set; } = string.Empty;
    public string? GuildIconUrl { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<TenantUser> TenantUsers { get; set; } = [];
    public ICollection<TenantSubscription> Subscriptions { get; set; } = [];
    public ICollection<TenantModuleSelection> ModuleSelections { get; set; } = [];
    public TenantPlanState? PlanState { get; set; }
    public GuildSettings? GuildSettings { get; set; }
    public ICollection<TenantMonthlyUsage> MonthlyUsages { get; set; } = [];
    public TenantCreditBalance? CreditBalance { get; set; }
}
