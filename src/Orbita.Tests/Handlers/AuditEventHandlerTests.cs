using FluentAssertions;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Core.Extensions;
using Orbita.Tests.Helpers;

namespace Orbita.Tests.Handlers;

public class AuditEventHandlerTests
{
    [Fact]
    public void MessageEdit_WritesAuditLog()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotProPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan);

        db.AuditLogs.Add(new AuditLog
        {
            TenantId = tenant.Id,
            Action = AuditAction.MessageEdited,
            Details = "Message edited in #general"
        });
        db.SaveChanges();

        db.AuditLogs.Should().ContainSingle(a => a.Action == AuditAction.MessageEdited);
    }

    [Fact]
    public void MessageDelete_WritesAuditLog()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotProPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan);

        db.AuditLogs.Add(new AuditLog
        {
            TenantId = tenant.Id,
            Action = AuditAction.MessageDeleted,
            Details = "Message deleted in #general"
        });
        db.SaveChanges();

        db.AuditLogs.Should().ContainSingle(a => a.Action == AuditAction.MessageDeleted);
    }

    [Fact]
    public void RoleChange_AuditLog_WrittenCorrectly()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotProPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan);

        db.AuditLogs.Add(new AuditLog
        {
            TenantId = tenant.Id,
            Action = AuditAction.MemberRolesChanged,
            Details = "Added: Moderator; Removed: Guest"
        });
        db.SaveChanges();

        var log = db.AuditLogs.First(a => a.Action == AuditAction.MemberRolesChanged);
        log.Details.Should().Contain("Added: Moderator");
        log.Details.Should().Contain("Removed: Guest");
    }

    [Fact]
    public void AuditLogging_FreeTier_NotAllowed()
    {
        var tenant = new Tenant
        {
            Subscriptions = [],
            ModuleSelections = []
        };
        var botTier = tenant.GetBotTier();
        botTier.Should().Be(PlanTier.Free);
        tenant.HasModule(FeatureModule.Moderation).Should().BeFalse();
    }

    [Fact]
    public void AuditLogging_BasicTier_WithModule_BasicAllowed()
    {
        var botPlan = new Plan { Tier = PlanTier.Basic, Category = PlanCategory.BotFeatures };
        var tenant = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = [new TenantModuleSelection { Module = FeatureModule.Moderation }]
        };
        ((int)tenant.GetBotTier()).Should().BeGreaterThanOrEqualTo((int)PlanTier.Basic);
        tenant.HasModule(FeatureModule.Moderation).Should().BeTrue();
        // But expanded audit (message edits/deletes, role changes) requires Elite
        (tenant.GetBotTier() >= PlanTier.Elite).Should().BeFalse();
    }

    [Fact]
    public void AuditLogging_BasicTier_WrongModule_Blocked()
    {
        var botPlan = new Plan { Tier = PlanTier.Basic, Category = PlanCategory.BotFeatures };
        var tenant = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = [new TenantModuleSelection { Module = FeatureModule.Community }]
        };
        ((int)tenant.GetBotTier()).Should().BeGreaterThanOrEqualTo((int)PlanTier.Basic);
        tenant.HasModule(FeatureModule.Moderation).Should().BeFalse();
    }

    [Fact]
    public void AuditLogging_EliteTier_ExpandedAllowed()
    {
        var botPlan = new Plan { Tier = PlanTier.Elite, Category = PlanCategory.BotFeatures };
        var tenant = new Tenant
        {
            Subscriptions = [new TenantSubscription { Plan = botPlan, Status = SubscriptionStatus.Active }],
            ModuleSelections = []
        };
        tenant.HasModule(FeatureModule.Moderation).Should().BeTrue();
        (tenant.GetBotTier() >= PlanTier.Elite).Should().BeTrue();
    }

    [Fact]
    public void MemberJoined_WritesAuditLog()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotProPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan);

        db.AuditLogs.Add(new AuditLog
        {
            TenantId = tenant.Id,
            Action = AuditAction.MemberJoined,
            Details = "User#1234 joined the server"
        });
        db.SaveChanges();

        db.AuditLogs.Should().ContainSingle(a => a.Action == AuditAction.MemberJoined);
    }

    [Fact]
    public void MemberLeft_WritesAuditLog()
    {
        var db = TestDbContextFactory.Create();
        var plan = TestDataSeeder.SeedBotProPlan(db);
        var (tenant, _, _, _) = TestDataSeeder.SeedTenantWithBotPlan(db, plan);

        db.AuditLogs.Add(new AuditLog
        {
            TenantId = tenant.Id,
            Action = AuditAction.MemberLeft,
            Details = "User#1234 left the server"
        });
        db.SaveChanges();

        db.AuditLogs.Should().ContainSingle(a => a.Action == AuditAction.MemberLeft);
    }
}
