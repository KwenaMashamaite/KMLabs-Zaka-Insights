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

            builder.Property(budget => budget.Amount)
                .HasPrecision(18, 2);

            builder.Property(budget => budget.PayDay)
                .IsRequired();

            builder.Property(budget => budget.IsCommitted)
                .IsRequired();

            builder.Property(budget => budget.IsFinalized)
                .IsRequired();

            builder.HasIndex(budget => new
            {
                budget.UserId,
                budget.FromMonth,
                budget.ToMonth
            });
        }
    }
}
