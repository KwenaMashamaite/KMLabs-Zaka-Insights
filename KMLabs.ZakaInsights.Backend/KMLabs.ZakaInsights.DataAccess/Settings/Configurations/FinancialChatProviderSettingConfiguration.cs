using KMLabs.ZakaInsights.DataAccess.Settings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Settings.Configurations;

/// <summary>Configures the non-secret interactive Financial Chat provider override.</summary>
public sealed class FinancialChatProviderSettingConfiguration : IEntityTypeConfiguration<FinancialChatProviderSetting>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<FinancialChatProviderSetting> builder)
    {
        builder.ToTable("FinancialChatProviderSettings");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.Provider).HasMaxLength(40).IsRequired();
        builder.Property(item => item.Model).HasMaxLength(120).IsRequired();
        builder.Property(item => item.Reasoning).HasMaxLength(20);
    }
}
