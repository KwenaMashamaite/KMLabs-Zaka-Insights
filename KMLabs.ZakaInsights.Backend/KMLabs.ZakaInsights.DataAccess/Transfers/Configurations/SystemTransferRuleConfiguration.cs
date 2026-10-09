using KMLabs.ZakaInsights.DataAccess.Transfers.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Transfers.Configurations
{
    /// <summary>Configures persistence for system transfer rules.</summary>
    internal sealed class SystemTransferRuleConfiguration : IEntityTypeConfiguration<SystemTransferRule>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<SystemTransferRule> builder)
        {
            builder.ToTable("SystemTransferRules");

            builder.HasKey(rule => rule.Id);

            builder.Property(rule => rule.Key)
                .HasMaxLength(100)
                .IsRequired();

            builder.Property(rule => rule.Name)
                .HasMaxLength(120)
                .IsRequired();

            builder.Property(rule => rule.Provider)
                .HasMaxLength(80)
                .IsRequired();

            builder.Property(rule => rule.Type)
                .HasConversion<string>()
                .HasMaxLength(40)
                .IsRequired();

            builder.Property(rule => rule.SourcePattern)
                .HasMaxLength(300)
                .IsRequired();

            builder.Property(rule => rule.DestinationPattern)
                .HasMaxLength(300)
                .IsRequired();

            builder.Property(rule => rule.MatchRequirements)
                .HasMaxLength(500)
                .IsRequired();

            builder.HasIndex(rule => rule.Key)
                .IsUnique();
        }
    }
}
