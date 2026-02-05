using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;
using Orbita.Core.Enums;

namespace Orbita.Infrastructure.Data.Configurations;

public class PlanConfiguration : IEntityTypeConfiguration<Plan>
{
    public void Configure(EntityTypeBuilder<Plan> builder)
    {
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name).HasMaxLength(100).IsRequired();
        builder.Property(p => p.Tier).HasConversion<string>().HasMaxLength(50);
        builder.Property(p => p.Category).HasConversion<string>().HasMaxLength(50);
        builder.Property(p => p.MonthlyPriceUsd).HasColumnType("decimal(10,2)");
        builder.Property(p => p.StripePriceId).HasMaxLength(200);

        builder.HasData(
            // Existing Free plan (now Translation category)
            new Plan { Id = 1, Name = "Free", Tier = PlanTier.Free, Category = PlanCategory.Translation, MaxModules = 0, MonthlyCharacterLimit = 15_000, SupportsAutoRouting = false, SupportsFallback = false, MonthlyPriceUsd = 0m, IsActive = true },
            // Deactivate old plans
            new Plan { Id = 2, Name = "Basic", Tier = PlanTier.Basic, Category = PlanCategory.Translation, MaxModules = 0, MonthlyCharacterLimit = 100_000, SupportsAutoRouting = false, SupportsFallback = false, MonthlyPriceUsd = 3.99m, IsActive = false },
            new Plan { Id = 3, Name = "Pro", Tier = PlanTier.Pro, Category = PlanCategory.Translation, MaxModules = 0, MonthlyCharacterLimit = 400_000, SupportsAutoRouting = true, SupportsFallback = true, MonthlyPriceUsd = 11.99m, IsActive = false },
            new Plan { Id = 4, Name = "Elite", Tier = PlanTier.Elite, Category = PlanCategory.Translation, MaxModules = 0, MonthlyCharacterLimit = 900_000, SupportsAutoRouting = true, SupportsFallback = true, MonthlyPriceUsd = 19.99m, IsActive = false },
            // New Translation plans
            new Plan { Id = 5, Name = "Translate Starter", Tier = PlanTier.Basic, Category = PlanCategory.Translation, MaxModules = 0, MonthlyCharacterLimit = 150_000, SupportsAutoRouting = false, SupportsFallback = false, MonthlyPriceUsd = 4.99m, IsActive = true },
            new Plan { Id = 6, Name = "Translate Plus", Tier = PlanTier.Pro, Category = PlanCategory.Translation, MaxModules = 0, MonthlyCharacterLimit = 400_000, SupportsAutoRouting = true, SupportsFallback = true, MonthlyPriceUsd = 9.99m, IsActive = true },
            new Plan { Id = 7, Name = "Translate Pro", Tier = PlanTier.Elite, Category = PlanCategory.Translation, MaxModules = 0, MonthlyCharacterLimit = 900_000, SupportsAutoRouting = true, SupportsFallback = true, MonthlyPriceUsd = 14.99m, IsActive = true },
            // New Bot Features plans
            new Plan { Id = 8, Name = "Bot Starter", Tier = PlanTier.Basic, Category = PlanCategory.BotFeatures, MaxModules = 1, MonthlyCharacterLimit = 0, SupportsAutoRouting = false, SupportsFallback = false, MonthlyPriceUsd = 4.99m, IsActive = true },
            new Plan { Id = 9, Name = "Bot Plus", Tier = PlanTier.Pro, Category = PlanCategory.BotFeatures, MaxModules = 2, MonthlyCharacterLimit = 0, SupportsAutoRouting = false, SupportsFallback = false, MonthlyPriceUsd = 9.99m, IsActive = true },
            new Plan { Id = 10, Name = "Bot Pro", Tier = PlanTier.Elite, Category = PlanCategory.BotFeatures, MaxModules = 4, MonthlyCharacterLimit = 0, SupportsAutoRouting = false, SupportsFallback = false, MonthlyPriceUsd = 14.99m, IsActive = true }
        );
    }
}
