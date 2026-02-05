using Microsoft.EntityFrameworkCore;
using Orbita.Core.Entities;

namespace Orbita.Infrastructure.Data;

public class OrbitaDbContext : DbContext
{
    public OrbitaDbContext(DbContextOptions<OrbitaDbContext> options) : base(options) { }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantUser> TenantUsers => Set<TenantUser>();
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<PlanModelAllowance> PlanModelAllowances => Set<PlanModelAllowance>();
    public DbSet<TenantSubscription> TenantSubscriptions => Set<TenantSubscription>();
    public DbSet<TenantPlanState> TenantPlanStates => Set<TenantPlanState>();
    public DbSet<TenantMonthlyUsage> TenantMonthlyUsages => Set<TenantMonthlyUsage>();
    public DbSet<TenantCreditBalance> TenantCreditBalances => Set<TenantCreditBalance>();
    public DbSet<CreditPackPurchase> CreditPackPurchases => Set<CreditPackPurchase>();
    public DbSet<GuildSettings> GuildSettings => Set<GuildSettings>();
    public DbSet<ChannelSettings> ChannelSettings => Set<ChannelSettings>();
    public DbSet<ReactionRoleRule> ReactionRoleRules => Set<ReactionRoleRule>();
    public DbSet<AllowedAssignableRole> AllowedAssignableRoles => Set<AllowedAssignableRole>();
    public DbSet<TranslationLog> TranslationLogs => Set<TranslationLog>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ErrorLog> ErrorLogs => Set<ErrorLog>();
    public DbSet<TranslationVote> TranslationVotes => Set<TranslationVote>();
    public DbSet<GlossaryTerm> GlossaryTerms => Set<GlossaryTerm>();
    public DbSet<StarboardEntry> StarboardEntries => Set<StarboardEntry>();
    public DbSet<AutoModRule> AutoModRules => Set<AutoModRule>();
    public DbSet<UserLevel> UserLevels => Set<UserLevel>();
    public DbSet<LevelReward> LevelRewards => Set<LevelReward>();
    public DbSet<CustomCommand> CustomCommands => Set<CustomCommand>();
    public DbSet<TenantModuleSelection> TenantModuleSelections => Set<TenantModuleSelection>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrbitaDbContext).Assembly);
    }
}
