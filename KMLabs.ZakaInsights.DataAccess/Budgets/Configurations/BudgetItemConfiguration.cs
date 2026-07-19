using KMLabs.ZakaInsights.DataAccess.Budgets.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Configurations
{
    public sealed class BudgetItemConfiguration : IEntityTypeConfiguration<BudgetItem>
    {
        public void Configure(EntityTypeBuilder<BudgetItem> builder)
        {
            builder.ToTable("BudgetItems");

            builder.HasKey(budget => budget.Id);

            builder.Property(budget => budget.UserId)
                .IsRequired()
                .HasMaxLength(128);

            builder.Property(budget => budget.Name)
                .IsRequired()
                .HasMaxLength(120);

            builder.Property(budget => budget.Icon)
                .IsRequired()
                .HasMaxLength(40);

            builder.Property(budget => budget.Amount)
                .HasPrecision(18, 2);

            builder.Property(budget => budget.IsSystemGenerated)
                .IsRequired();

            builder.Property(budget => budget.IsRecurring)
                .HasDefaultValue(false);

            builder.Property(budget => budget.IsMinimumAmount)
                .HasDefaultValue(false);

            builder.Property(budget => budget.BudgetMonth);

            builder.Property(budget => budget.TransactionCategoryName)
                .HasMaxLength(120);

            builder.HasOne(budget => budget.Budget)
                .WithMany(period => period.BudgetItems)
                .HasForeignKey(budget => budget.BudgetId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(budget => budget.Rules)
                .WithOne(rule => rule.BudgetItem)
                .HasForeignKey(rule => rule.BudgetItemId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
