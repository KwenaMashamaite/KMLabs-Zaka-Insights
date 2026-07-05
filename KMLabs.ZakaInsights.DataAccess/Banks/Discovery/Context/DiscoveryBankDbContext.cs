using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context
{
    public class DiscoveryBankDbContext : DbContext
    {
        public DiscoveryBankDbContext(DbContextOptions<DiscoveryBankDbContext> options)
            : base(options)
        {
        }

        public DbSet<DiscoveryAccount> Accounts => Set<DiscoveryAccount>();

        public DbSet<DiscoveryStatementBase> Statements => Set<DiscoveryStatementBase>();
        public DbSet<DiscoveryCreditCardStatement> CreditCardStatements => Set<DiscoveryCreditCardStatement>();
        public DbSet<DiscoveryTransactionAccountStatement> TransactionAccountStatements => Set<DiscoveryTransactionAccountStatement>();
        public DbSet<DiscoverySavingsAccountStatement> SavingsAccountStatements => Set<DiscoverySavingsAccountStatement>();

        public DbSet<DiscoveryTransaction> Transactions => Set<DiscoveryTransaction>();
        public DbSet<DiscoveryTransactionType> TransactionTypes => Set<DiscoveryTransactionType>();
        public DbSet<DiscoveryTransactionCategoryOverrideRule> TransactionCategoryOverrideRules => Set<DiscoveryTransactionCategoryOverrideRule>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("discovery");

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(DiscoveryBankDbContext).Assembly,
                t => t.Namespace != null && t.Namespace.Contains("Discovery"));

            base.OnModelCreating(modelBuilder);
        }
    }
}
