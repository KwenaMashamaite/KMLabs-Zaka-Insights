using KMLabs.ZakaInsights.DataAccess.Budgets.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Configurations
{
    public sealed class BudgetComponentConfiguration : IEntityTypeConfiguration<BudgetComponent>
    {
        public void Configure(EntityTypeBuilder<BudgetComponent> builder)
        {
            builder.ToTable("BudgetComponents");

            builder.HasKey(component => component.Id);

            builder.Property(component => component.UserId)
                .IsRequired()
                .HasMaxLength(128);

            builder.Property(component => component.IsExcluded)
                .IsRequired();

            builder.HasIndex(component => component.ChildBudgetId)
                .IsUnique()
                .HasFilter("\"IsExcluded\" = FALSE");

            builder.HasOne(component => component.ParentBudget)
                .WithMany(budget => budget.Components)
                .HasForeignKey(component => component.ParentBudgetId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(component => component.ChildBudget)
                .WithMany(budget => budget.ParentComponents)
                .HasForeignKey(component => component.ChildBudgetId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
