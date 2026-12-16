using KMLabs.ZakaInsights.DataAccess.Settings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Settings.Configurations;

/// <summary>Configures the isolated AiWorkloadUsage monitoring table.</summary>
public sealed class AiWorkloadUsageConfiguration : IEntityTypeConfiguration<AiWorkloadUsage>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AiWorkloadUsage> builder)
    {
        builder.ToTable("AiWorkloadUsage");
        builder.HasKey(item => new { item.Day, item.Provider, item.Model, item.Workload });
        builder.Property(item => item.Provider).HasMaxLength(40);
        builder.Property(item => item.Model).HasMaxLength(120);
        builder.Property(item => item.Workload).HasMaxLength(40);
    }
}
