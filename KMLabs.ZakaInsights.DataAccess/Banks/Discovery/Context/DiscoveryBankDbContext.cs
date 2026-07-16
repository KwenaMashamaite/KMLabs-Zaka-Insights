using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context
{
    /// <summary>
    /// Provides persistence for Discovery accounts, statements and transactions.
    /// </summary>
    public class DiscoveryBankDbContext : DbContext
    {
        private readonly KMLabs.ZakaInsights.DataAccess.Interfaces.IDataEncryptor _dataEncryptor;

        /// <summary>
        /// Initializes a new instance of the <see cref="DiscoveryBankDbContext"/> class.
        /// </summary>
        /// <param name="options">The options used to configure the database context.</param>
        /// <param name="dataEncryptor">The service that protects sensitive values stored by the context.</param>
        public DiscoveryBankDbContext(
            DbContextOptions<DiscoveryBankDbContext> options,
            KMLabs.ZakaInsights.DataAccess.Interfaces.IDataEncryptor dataEncryptor)
            : base(options)
        {
            _dataEncryptor = dataEncryptor;
        }

        /// <summary>Gets the Discovery accounts.</summary>
        public DbSet<DiscoveryAccount> Accounts => Set<DiscoveryAccount>();

        /// <summary>Gets all imported Discovery statements.</summary>
        public DbSet<DiscoveryStatementBase> Statements => Set<DiscoveryStatementBase>();
        /// <summary>Gets the imported Discovery credit-card statements.</summary>
        public DbSet<DiscoveryCreditCardStatement> CreditCardStatements => Set<DiscoveryCreditCardStatement>();
        /// <summary>Gets the imported Discovery transaction-account statements.</summary>
        public DbSet<DiscoveryTransactionAccountStatement> TransactionAccountStatements => Set<DiscoveryTransactionAccountStatement>();
        /// <summary>Gets the imported Discovery savings-account statements.</summary>
        public DbSet<DiscoverySavingsAccountStatement> SavingsAccountStatements => Set<DiscoverySavingsAccountStatement>();

        /// <summary>Gets the imported Discovery transactions.</summary>
        public DbSet<DiscoveryTransaction> Transactions => Set<DiscoveryTransaction>();
        /// <summary>Gets the supported Discovery transaction types.</summary>
        public DbSet<DiscoveryTransactionType> TransactionTypes => Set<DiscoveryTransactionType>();
        /// <summary>Gets the transaction category override rules.</summary>
        public DbSet<DiscoveryTransactionCategoryOverrideRule> TransactionCategoryOverrideRules => Set<DiscoveryTransactionCategoryOverrideRule>();

        /// <inheritdoc />
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("discovery");

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(DiscoveryBankDbContext).Assembly,
                t => t.Namespace != null && t.Namespace.Contains("Discovery"));

            KMLabs.ZakaInsights.DataAccess.Security.EncryptedModelBuilderExtensions.ApplyDataEncryption(
                modelBuilder,
                _dataEncryptor);

            base.OnModelCreating(modelBuilder);
        }
    }
}
