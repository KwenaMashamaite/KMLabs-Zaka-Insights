using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Configurations
{
    public class DiscoveryTransactionNameRuleConfiguration : IEntityTypeConfiguration<DiscoveryTransactionNameRule>
    {
        public void Configure(EntityTypeBuilder<DiscoveryTransactionNameRule> builder)
        {
            builder.ToTable("TransactionNameRules");

            builder.HasKey(rule => rule.Id);

            builder.Property(rule => rule.Id)
                .UseIdentityByDefaultColumn();

            builder.Property(rule => rule.UserId)
                .IsRequired();

            builder.Property(rule => rule.Description)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(rule => rule.Name)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(rule => rule.ApplyToFutureTransactions)
                .IsRequired();

            builder.Property(rule => rule.CreatedAtUtc)
                .IsRequired();

            builder.HasIndex(rule => new { rule.UserId, rule.TransactionId });
            builder.HasIndex(rule => new { rule.UserId, rule.Description });
        }
    }
}
