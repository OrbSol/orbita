using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orbita.Core.Entities;
using Orbita.Core.Enums;

namespace Orbita.Infrastructure.Data.Configurations;

public class PlanModelAllowanceConfiguration : IEntityTypeConfiguration<PlanModelAllowance>
{
    public void Configure(EntityTypeBuilder<PlanModelAllowance> builder)
    {
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Provider).HasConversion<string>().HasMaxLength(50);

        builder.HasOne(p => p.Plan)
            .WithMany(p => p.ModelAllowances)
            .HasForeignKey(p => p.PlanId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasData(
            // Free plan (Id 1): Azure only
            new PlanModelAllowance { Id = 8, PlanId = 1, Provider = TranslationProvider.AzureTranslator, IsAllowed = true, Priority = 1, MonthlyCharacterCap = 15_000 },
            // Old Basic plan (Id 2): Azure only (100K total) — kept for migration
            new PlanModelAllowance { Id = 1, PlanId = 2, Provider = TranslationProvider.AzureTranslator, IsAllowed = true, Priority = 1, MonthlyCharacterCap = 100_000 },
            // Old Pro plan (Id 3): Azure + Google
            new PlanModelAllowance { Id = 2, PlanId = 3, Provider = TranslationProvider.AzureTranslator, IsAllowed = true, Priority = 1, MonthlyCharacterCap = 400_000 },
            new PlanModelAllowance { Id = 3, PlanId = 3, Provider = TranslationProvider.GoogleCloudTranslate, IsAllowed = true, Priority = 2, MonthlyCharacterCap = 125_000 },
            new PlanModelAllowance { Id = 4, PlanId = 3, Provider = TranslationProvider.DeepL, IsAllowed = false, Priority = 3, MonthlyCharacterCap = null },
            // Old Elite plan (Id 4): all three
            new PlanModelAllowance { Id = 5, PlanId = 4, Provider = TranslationProvider.AzureTranslator, IsAllowed = true, Priority = 1, MonthlyCharacterCap = 900_000 },
            new PlanModelAllowance { Id = 6, PlanId = 4, Provider = TranslationProvider.GoogleCloudTranslate, IsAllowed = true, Priority = 2, MonthlyCharacterCap = 175_000 },
            new PlanModelAllowance { Id = 7, PlanId = 4, Provider = TranslationProvider.DeepL, IsAllowed = true, Priority = 3, MonthlyCharacterCap = 50_000 },
            // Translate Starter (Id 5): Azure 150K
            new PlanModelAllowance { Id = 9, PlanId = 5, Provider = TranslationProvider.AzureTranslator, IsAllowed = true, Priority = 1, MonthlyCharacterCap = 150_000 },
            // Translate Plus (Id 6): Azure 400K + Google 125K
            new PlanModelAllowance { Id = 10, PlanId = 6, Provider = TranslationProvider.AzureTranslator, IsAllowed = true, Priority = 1, MonthlyCharacterCap = 400_000 },
            new PlanModelAllowance { Id = 11, PlanId = 6, Provider = TranslationProvider.GoogleCloudTranslate, IsAllowed = true, Priority = 2, MonthlyCharacterCap = 125_000 },
            // Translate Pro (Id 7): Azure 900K + Google 200K + DeepL 75K
            new PlanModelAllowance { Id = 12, PlanId = 7, Provider = TranslationProvider.AzureTranslator, IsAllowed = true, Priority = 1, MonthlyCharacterCap = 900_000 },
            new PlanModelAllowance { Id = 13, PlanId = 7, Provider = TranslationProvider.GoogleCloudTranslate, IsAllowed = true, Priority = 2, MonthlyCharacterCap = 200_000 },
            new PlanModelAllowance { Id = 14, PlanId = 7, Provider = TranslationProvider.DeepL, IsAllowed = true, Priority = 3, MonthlyCharacterCap = 75_000 }
        );
    }
}
