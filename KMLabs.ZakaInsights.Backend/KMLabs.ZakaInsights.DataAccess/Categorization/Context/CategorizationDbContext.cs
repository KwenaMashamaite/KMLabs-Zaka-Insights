using KMLabs.ZakaInsights.DataAccess.Categorization.Entities;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Categorization.Context
{
    public sealed class CategorizationDbContext : DbContext
    {
        public CategorizationDbContext(DbContextOptions<CategorizationDbContext> options)
            : base(options)
        {
        }

        public DbSet<TransactionCategory> TransactionCategories => Set<TransactionCategory>();

        /// <summary>Presentation preferences for imported bank categories.</summary>
        public DbSet<BankTransactionCategoryIcon> BankTransactionCategoryIcons => Set<BankTransactionCategoryIcon>();

        public DbSet<CustomTransactionCategory> CustomTransactionCategories => Set<CustomTransactionCategory>();

        public DbSet<TransactionCategoryRule> TransactionCategoryRules => Set<TransactionCategoryRule>();

        public DbSet<TransactionCategoryComponent> TransactionCategoryComponents => Set<TransactionCategoryComponent>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("categorization");

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(CategorizationDbContext).Assembly,
                type => type.Namespace != null && type.Namespace.Contains("Categorization"));

            base.OnModelCreating(modelBuilder);
        }
    }
}
