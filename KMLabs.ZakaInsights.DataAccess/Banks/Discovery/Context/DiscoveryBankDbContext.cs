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
        /// <summary>Gets the immutable transaction override history.</summary>
        public DbSet<DiscoveryTransactionOverrideHistory> TransactionOverrideHistory => Set<DiscoveryTransactionOverrideHistory>();
        /// <summary>Gets the supported Discovery transaction types.</summary>
        public DbSet<DiscoveryTransactionType> TransactionTypes => Set<DiscoveryTransactionType>();
        /// <summary>Gets the transaction category override rules.</summary>
        public DbSet<DiscoveryTransactionCategoryOverrideRule> TransactionCategoryOverrideRules => Set<DiscoveryTransactionCategoryOverrideRule>();
        /// <summary>Gets the customer-defined transaction name rules.</summary>
        public DbSet<DiscoveryTransactionNameRule> TransactionNameRules => Set<DiscoveryTransactionNameRule>();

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

        /// <inheritdoc />
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            RecordOverrideHistory();
            return base.SaveChangesAsync(cancellationToken);
        }

        private void RecordOverrideHistory()
        {
            var changedAtUtc = DateTime.UtcNow;
            foreach (var entry in ChangeTracker.Entries<DiscoveryTransaction>()
                         .Where(entry => entry.State is EntityState.Added or EntityState.Modified)
                         .ToList())
            {
                RecordChange(entry, nameof(DiscoveryTransaction.DetailsOverride), "Description",
                    nameof(DiscoveryTransaction.DescriptionOverrideChangedAtUtc), changedAtUtc);
                RecordChange(entry, nameof(DiscoveryTransaction.TypeOverride), "Category",
                    nameof(DiscoveryTransaction.CategoryOverrideChangedAtUtc), changedAtUtc);
            }
        }

        private void RecordChange(
            Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<DiscoveryTransaction> entry,
            string valuePropertyName,
            string field,
            string changedAtPropertyName,
            DateTime changedAtUtc)
        {
            var valueProperty = entry.Property<string?>(valuePropertyName);
            var changed = entry.State == EntityState.Added
                ? valueProperty.CurrentValue != null
                : valueProperty.IsModified && !string.Equals(valueProperty.OriginalValue, valueProperty.CurrentValue, StringComparison.Ordinal);
            if (!changed)
                return;

            entry.Property<DateTime?>(changedAtPropertyName).CurrentValue = valueProperty.CurrentValue == null ? null : changedAtUtc;
            TransactionOverrideHistory.Add(new DiscoveryTransactionOverrideHistory
            {
                Transaction = entry.Entity,
                Field = field,
                PreviousValue = entry.State == EntityState.Added ? null : valueProperty.OriginalValue,
                NewValue = valueProperty.CurrentValue,
                ChangedAtUtc = changedAtUtc
            });
        }
    }
}
