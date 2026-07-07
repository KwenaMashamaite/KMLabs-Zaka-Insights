using KMLabs.ZakaInsights.DataAccess.Budgets.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Configurations
{
    public sealed class BudgetConfiguration : IEntityTypeConfiguration<Budget>
    {
        public void Configure(EntityTypeBuilder<Budget> builder)
        {
            builder.ToTable("Budgets");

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

            builder.Property(budget => budget.SalaryMonth);

            builder.Property(budget => budget.TransactionCategoryName)
                .HasMaxLength(120);

            builder.HasOne(budget => budget.Salary)
                .WithMany(salary => salary.Budgets)
                .HasForeignKey(budget => budget.SalaryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(budget => budget.Rules)
                .WithOne(rule => rule.Budget)
                .HasForeignKey(rule => rule.BudgetId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
