using KMLabs.ZakaInsights.DataAccess.Settings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Settings.Configurations;

/// <summary>Configures the isolated AiBudgetThreshold monitoring table.</summary>
public sealed class AiBudgetThresholdConfiguration : IEntityTypeConfiguration<AiBudgetThreshold>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AiBudgetThreshold> builder)
    {
        builder.ToTable("AiBudgetThreshold");
        builder.HasKey(item => new { item.Provider, item.ProjectId, item.Month, item.Threshold });
        builder.Property(item => item.Provider).HasMaxLength(40);
        builder.Property(item => item.ProjectId).HasMaxLength(120);
    }
}
