using KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Provides persistence for Capitec accounts, statements, transactions and statement summaries.
/// </summary>
public class CapitecBankDbContext : DbContext
{
    private readonly KMLabs.ZakaInsights.DataAccess.Interfaces.IDataEncryptor _dataEncryptor;

    /// <summary>
    /// Initializes a new instance of the <see cref="CapitecBankDbContext"/> class.
    /// </summary>
    /// <param name="options">The options used to configure the database context.</param>
    /// <param name="dataEncryptor">The service that protects sensitive values stored by the context.</param>
    public CapitecBankDbContext(
        DbContextOptions<CapitecBankDbContext> options,
        KMLabs.ZakaInsights.DataAccess.Interfaces.IDataEncryptor dataEncryptor)
        : base(options)
    {
        _dataEncryptor = dataEncryptor;
    }

    /// <summary>Gets the Capitec accounts.</summary>
    public DbSet<Account> Accounts => Set<Account>();
    /// <summary>Gets the supported Capitec account types.</summary>
    public DbSet<AccountType> AccountTypes => Set<AccountType>();
    /// <summary>Gets the imported Capitec statements.</summary>
    public DbSet<Statement> Statements => Set<Statement>();
    /// <summary>Gets the imported Capitec transactions.</summary>
    public DbSet<Transaction> Transactions => Set<Transaction>();
    /// <summary>Gets the immutable transaction override history.</summary>
    public DbSet<TransactionOverrideHistory> TransactionOverrideHistory => Set<TransactionOverrideHistory>();
    /// <summary>Gets the transaction category override rules.</summary>
    public DbSet<TransactionCategoryOverrideRule> TransactionCategoryOverrideRules => Set<TransactionCategoryOverrideRule>();
    /// <summary>Gets the customer-defined transaction name rules.</summary>
    public DbSet<TransactionNameRule> TransactionNameRules => Set<TransactionNameRule>();
    /// <summary>Gets the transaction classifications.</summary>
    public DbSet<Classification> Classifications => Set<Classification>();
    /// <summary>Gets the statement summary groups.</summary>
    public DbSet<SummaryGroup> SummaryGroups => Set<SummaryGroup>();
    /// <summary>Gets the issued statement summaries.</summary>
    public DbSet<StatementIssuedSummary> StatementIssuedSummaries => Set<StatementIssuedSummary>();
    /// <summary>Gets the issued statement summary items.</summary>
    public DbSet<StatementIssuedSummaryItem> StatementIssuedSummaryItems => Set<StatementIssuedSummaryItem>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("capitec");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CapitecBankDbContext).Assembly,
                t => t.Namespace != null && t.Namespace.Contains("Capitec"));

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
        foreach (var entry in ChangeTracker.Entries<Transaction>()
                     .Where(entry => entry.State is EntityState.Added or EntityState.Modified)
                     .ToList())
        {
            RecordChange(entry, nameof(Transaction.DescriptionOverride), "Description",
                nameof(Transaction.DescriptionOverrideChangedAtUtc), changedAtUtc);
            RecordChange(entry, nameof(Transaction.CategoryOverride), "Category",
                nameof(Transaction.CategoryOverrideChangedAtUtc), changedAtUtc);
        }
    }

    private void RecordChange(
        Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<Transaction> entry,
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
        TransactionOverrideHistory.Add(new TransactionOverrideHistory
        {
            Transaction = entry.Entity,
            Field = field,
            PreviousValue = entry.State == EntityState.Added ? null : valueProperty.OriginalValue,
            NewValue = valueProperty.CurrentValue,
            ChangedAtUtc = changedAtUtc
        });
    }
}
