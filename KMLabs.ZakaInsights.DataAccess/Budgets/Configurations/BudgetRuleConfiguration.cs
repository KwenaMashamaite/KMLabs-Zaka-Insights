using KMLabs.ZakaInsights.DataAccess.Budgets.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Configurations
{
    public sealed class BudgetRuleConfiguration : IEntityTypeConfiguration<BudgetRule>
    {
        public void Configure(EntityTypeBuilder<BudgetRule> builder)
        {
            builder.ToTable("BudgetRules");

            builder.HasKey(rule => rule.Id);

            builder.Property(rule => rule.UserId)
                .IsRequired()
                .HasMaxLength(128);

            builder.Property(rule => rule.Provider)
                .HasMaxLength(40);

            builder.Property(rule => rule.Category)
                .HasMaxLength(120);

            builder.Property(rule => rule.DescriptionValue)
                .HasMaxLength(240);

            builder.Property(rule => rule.Name)
                .HasMaxLength(120);

            builder.Property(rule => rule.DescriptionMatchType)
                .HasConversion<int?>();
        }
    }
}
