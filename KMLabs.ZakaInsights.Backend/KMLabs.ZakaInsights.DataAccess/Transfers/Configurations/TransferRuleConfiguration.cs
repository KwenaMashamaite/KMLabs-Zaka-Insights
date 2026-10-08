using KMLabs.ZakaInsights.DataAccess.Transfers.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Transfers.Configurations
{
    /// <summary>Configures customer-defined transfer rules.</summary>
    public sealed class TransferRuleConfiguration : IEntityTypeConfiguration<TransferRule>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<TransferRule> builder)
        {
            builder.ToTable("TransferRules");

            builder.HasKey(rule => rule.Id);

            builder.Property(rule => rule.UserId)
                .HasMaxLength(64);

            builder.Property(rule => rule.Name)
                .HasMaxLength(120);

            builder.Property(rule => rule.Type)
                .HasConversion<string>()
                .HasMaxLength(32);

            builder.Property(rule => rule.SourceProvider)
                .HasMaxLength(64);

            builder.Property(rule => rule.SourceAccountNumber)
                .HasMaxLength(512);

            builder.Property(rule => rule.SourceDescription)
                .HasMaxLength(2000);

            builder.Property(rule => rule.SourceCategory)
                .HasMaxLength(1000);

            builder.Property(rule => rule.DestinationProvider)
                .HasMaxLength(64);

            builder.Property(rule => rule.DestinationAccountNumber)
                .HasMaxLength(512);

            builder.Property(rule => rule.DestinationDescription)
                .HasMaxLength(2000);

            builder.Property(rule => rule.DestinationCategory)
                .HasMaxLength(1000);

            builder.HasIndex(rule => rule.UserId);
        }
    }
}
