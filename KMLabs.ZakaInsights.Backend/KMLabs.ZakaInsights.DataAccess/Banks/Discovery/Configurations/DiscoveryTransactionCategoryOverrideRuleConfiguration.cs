using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Configurations
{
    public class DiscoveryTransactionCategoryOverrideRuleConfiguration : IEntityTypeConfiguration<DiscoveryTransactionCategoryOverrideRule>
    {
        public void Configure(EntityTypeBuilder<DiscoveryTransactionCategoryOverrideRule> builder)
        {
            builder.ToTable("TransactionCategoryOverrideRules");

            builder.HasKey(rule => rule.Id);

            builder.Property(rule => rule.Id)
                .UseIdentityByDefaultColumn();

            builder.Property(rule => rule.UserId)
                .IsRequired();

            builder.Property(rule => rule.Description)
                .IsRequired();

            builder.Property(rule => rule.Category)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(rule => rule.OverrideCategory)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(rule => rule.CreatedAtUtc)
                .IsRequired();

            builder.HasIndex(rule => new { rule.UserId, rule.Description, rule.Category })
                .IsUnique();
        }
    }
}
