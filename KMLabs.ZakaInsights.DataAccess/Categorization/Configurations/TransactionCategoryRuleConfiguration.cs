using KMLabs.ZakaInsights.DataAccess.Categorization.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Categorization.Configurations
{
    public sealed class TransactionCategoryRuleConfiguration : IEntityTypeConfiguration<TransactionCategoryRule>
    {
        public void Configure(EntityTypeBuilder<TransactionCategoryRule> builder)
        {
            builder.ToTable("TransactionCategoryRules");

            builder.HasKey(rule => rule.Id);

            builder.Property(rule => rule.UserId)
                .IsRequired()
                .HasMaxLength(128);

            builder.Property(rule => rule.Provider)
                .IsRequired()
                .HasMaxLength(40);

            builder.Property(rule => rule.MatchType)
                .IsRequired()
                .HasMaxLength(40);

            builder.Property(rule => rule.MatchValue)
                .IsRequired()
                .HasMaxLength(240);
        }
    }
}
