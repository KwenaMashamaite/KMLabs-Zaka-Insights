using KMLabs.ZakaInsights.DataAccess.Budgets.Entities;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Context
{
    /// <summary>
    /// Provides persistence for budgets, salary allocations, components and rules.
    /// </summary>
    public sealed class BudgetsDbContext : DbContext
    {
        private readonly KMLabs.ZakaInsights.DataAccess.Interfaces.IDataEncryptor _dataEncryptor;

        /// <summary>
        /// Initializes a new instance of the <see cref="BudgetsDbContext"/> class.
        /// </summary>
        /// <param name="options">The options used to configure the database context.</param>
        /// <param name="dataEncryptor">The service that protects sensitive values stored by the context.</param>
        public BudgetsDbContext(
            DbContextOptions<BudgetsDbContext> options,
            KMLabs.ZakaInsights.DataAccess.Interfaces.IDataEncryptor dataEncryptor)
            : base(options)
        {
            _dataEncryptor = dataEncryptor;
        }

        /// <summary>Gets the budgets.</summary>
        public DbSet<Budget> Budgets => Set<Budget>();

        /// <summary>Gets the salary amounts allocated to budgets.</summary>
        public DbSet<BudgetSalary> BudgetSalaries => Set<BudgetSalary>();

        /// <summary>Gets the budget rules.</summary>
        public DbSet<BudgetRule> BudgetRules => Set<BudgetRule>();

        /// <summary>Gets the budget components.</summary>
        public DbSet<BudgetComponent> BudgetComponents => Set<BudgetComponent>();

        /// <inheritdoc />
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("budgets");

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(BudgetsDbContext).Assembly,
                type => type.Namespace != null && type.Namespace.Contains("Budgets"));

            KMLabs.ZakaInsights.DataAccess.Security.EncryptedModelBuilderExtensions.ApplyDataEncryption(
                modelBuilder,
                _dataEncryptor);

            base.OnModelCreating(modelBuilder);
        }
    }
}
