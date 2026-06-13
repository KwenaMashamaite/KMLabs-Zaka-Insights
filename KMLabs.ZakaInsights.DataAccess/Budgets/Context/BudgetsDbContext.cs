using KMLabs.ZakaInsights.DataAccess.Budgets.Entities;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Context
{
    public sealed class BudgetsDbContext : DbContext
    {
        public BudgetsDbContext(DbContextOptions<BudgetsDbContext> options)
            : base(options)
        {
        }

        public DbSet<Budget> Budgets => Set<Budget>();

        public DbSet<BudgetSalary> BudgetSalaries => Set<BudgetSalary>();

        public DbSet<BudgetRule> BudgetRules => Set<BudgetRule>();

        public DbSet<BudgetComponent> BudgetComponents => Set<BudgetComponent>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("budgets");

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(BudgetsDbContext).Assembly,
                type => type.Namespace != null && type.Namespace.Contains("Budgets"));

            base.OnModelCreating(modelBuilder);
        }
    }
}
