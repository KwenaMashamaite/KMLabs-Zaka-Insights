using KMLabs.ZakaInsights.DataAccess.Budgets.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Configurations
{
    public sealed class BudgetSalaryConfiguration : IEntityTypeConfiguration<BudgetSalary>
    {
        public void Configure(EntityTypeBuilder<BudgetSalary> builder)
        {
            builder.ToTable("BudgetSalaries");

            builder.HasKey(salary => salary.Id);

            builder.Property(salary => salary.UserId)
                .IsRequired()
                .HasMaxLength(128);

            builder.Property(salary => salary.Amount)
                .HasPrecision(18, 2);

            builder.Property(salary => salary.PayDay)
                .IsRequired();

            builder.Property(salary => salary.IsCommitted)
                .IsRequired();

            builder.HasIndex(salary => new
            {
                salary.UserId,
                salary.FromMonth,
                salary.ToMonth
            });
        }
    }
}
