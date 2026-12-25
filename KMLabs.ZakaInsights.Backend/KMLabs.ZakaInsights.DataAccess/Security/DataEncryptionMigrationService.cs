using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Context;
using System.Reflection;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Context;
using KMLabs.ZakaInsights.DataAccess.Budgets.Context;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Salary.Context;
using KMLabs.ZakaInsights.DataAccess.Savings.Context;
using KMLabs.ZakaInsights.DataAccess.Chat.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.DataAccess.Security;

/// <summary>
/// Rewrites existing sensitive values when encryption is enabled, disabled, or rotated.
/// </summary>
public sealed class DataEncryptionMigrationService : IDataEncryptionMigrationService
{
    private const int StateId = 1;
    private const int CurrentSchemaVersion = 4;
    private const string EmailLookupPurpose = "KMLabs.ZakaInsights.DataAccess.Auth.Entities.AuthUser.NormalizedEmail";
    private readonly AuthDbContext _authDb;
    private readonly CapitecBankDbContext _capitecDb;
    private readonly DiscoveryBankDbContext _discoveryDb;
    private readonly StandardBankPetrolCardDbContext _standardBankPetrolCardDb;
    private readonly BudgetsDbContext _budgetsDb;
    private readonly SavingsDbContext _savingsDb;
    private readonly SalaryDbContext _salaryDb;
    private readonly ChatDbContext _chatDb;
    private readonly CarFinanceDbContext? _carFinanceDb;
    private readonly IDataEncryptor _dataEncryptor;
    private readonly DataEncryptionOptions _options;
    private readonly ILogger<DataEncryptionMigrationService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DataEncryptionMigrationService"/> class.
    /// </summary>
    /// <param name="authDb">The authentication context containing identity data and encryption state.</param>
    /// <param name="capitecDb">The Capitec context containing protected statement and transaction values.</param>
    /// <param name="discoveryDb">The Discovery context containing protected statement and transaction values.</param>
    /// <param name="standardBankPetrolCardDb">The Standard Bank petrol-card context containing protected configuration and imported values.</param>
    /// <param name="budgetsDb">The budget context containing protected budget amounts.</param>
    /// <param name="savingsDb">The savings context containing protected goal, target and allocation amounts.</param>
    /// <param name="salaryDb">The salary context containing protected payslip data.</param>
    /// <param name="chatDb">The chat context containing protected AI conversation data.</param>
    /// <param name="dataEncryptor">The service used to protect values and create email lookup indexes.</param>
    /// <param name="options">The encryption state that existing values must match.</param>
    /// <param name="logger">The logger used to report startup rewrite activity without exposing protected values.</param>
    /// <param name="carFinanceDb">The optional context containing vehicle finance statement and transaction values to rewrite.</param>
    public DataEncryptionMigrationService(
        AuthDbContext authDb,
        CapitecBankDbContext capitecDb,
        DiscoveryBankDbContext discoveryDb,
        StandardBankPetrolCardDbContext standardBankPetrolCardDb,
        BudgetsDbContext budgetsDb,
        SavingsDbContext savingsDb,
        SalaryDbContext salaryDb,
        ChatDbContext chatDb,
        IDataEncryptor dataEncryptor,
        DataEncryptionOptions options,
        ILogger<DataEncryptionMigrationService> logger, CarFinanceDbContext? carFinanceDb = null)
    {
        _authDb = authDb;
        _capitecDb = capitecDb;
        _discoveryDb = discoveryDb;
        _standardBankPetrolCardDb = standardBankPetrolCardDb;
        _budgetsDb = budgetsDb;
        _savingsDb = savingsDb;
        _salaryDb = salaryDb;
        _chatDb = chatDb;
        _dataEncryptor = dataEncryptor;
        _options = options;
        _logger = logger;
        _carFinanceDb = carFinanceDb;
    }

    /// <inheritdoc />
    public async Task ApplyAsync(CancellationToken cancellationToken = default)
    {
        var desiredKeyId = _options.Enabled ? _options.ActiveKeyId : string.Empty;
        var state = await _authDb.Set<DataEncryptionState>()
            .SingleOrDefaultAsync(item => item.Id == StateId, cancellationToken);

        if (state is not null && state.Enabled == _options.Enabled &&
            string.Equals(state.ActiveKeyId, desiredKeyId, StringComparison.Ordinal) &&
            state.SchemaVersion == CurrentSchemaVersion)
        {
            _logger.LogDebug(
                "Data-at-rest encryption is already current for schema version {SchemaVersion}.",
                CurrentSchemaVersion);
            return;
        }

        _logger.LogInformation(
            "Applying the startup data-at-rest encryption rewrite. Encryption enabled: {EncryptionEnabled}; schema version: {SchemaVersion}.",
            _options.Enabled,
            CurrentSchemaVersion);

        var users = await _authDb.Users.ToListAsync(cancellationToken);
        foreach (var user in users)
        {
            MarkEncryptedPropertiesModified(_authDb, user);
            var normalizedEmail = user.Email.Trim().ToUpperInvariant();
            user.NormalizedEmail = _dataEncryptor.CreateLookup(normalizedEmail, EmailLookupPurpose);
        }

        await _authDb.SaveChangesAsync(cancellationToken);

        await RewriteAsync(_capitecDb, _capitecDb.Statements, cancellationToken);
        await RewriteAsync(_capitecDb, _capitecDb.Transactions, cancellationToken);
        await RewriteAsync(_capitecDb, _capitecDb.StatementIssuedSummaries, cancellationToken);
        await RewriteAsync(_capitecDb, _capitecDb.StatementIssuedSummaryItems, cancellationToken);

        await RewriteAsync(_discoveryDb, _discoveryDb.Statements, cancellationToken);
        await RewriteAsync(_discoveryDb, _discoveryDb.Transactions, cancellationToken);

        await RewriteAsync(_standardBankPetrolCardDb, _standardBankPetrolCardDb.PetrolCards, cancellationToken);
        await RewriteAsync(_standardBankPetrolCardDb, _standardBankPetrolCardDb.Statements, cancellationToken);
        await RewriteAsync(_standardBankPetrolCardDb, _standardBankPetrolCardDb.Transactions, cancellationToken);

        await RewriteAsync(_budgetsDb, _budgetsDb.BudgetItems, cancellationToken);
        await RewriteAsync(_budgetsDb, _budgetsDb.Budgets, cancellationToken);

        await RewriteAsync(_savingsDb, _savingsDb.Goals, cancellationToken);
        await RewriteAsync(_savingsDb, _savingsDb.Targets, cancellationToken);
        await RewriteAsync(_savingsDb, _savingsDb.AllocationCommits, cancellationToken);
        await RewriteAsync(_savingsDb, _savingsDb.Allocations, cancellationToken);

        var paySlips = await _salaryDb.PaySlips.Include(paySlip => paySlip.Items).ToListAsync(cancellationToken);
        foreach (var paySlip in paySlips)
        {
            MarkEncryptedPropertiesModified(_salaryDb, paySlip);
            foreach (var item in paySlip.Items)
            {
                MarkEncryptedPropertiesModified(_salaryDb, item);
            }
        }

        await _salaryDb.SaveChangesAsync(cancellationToken);

        await RewriteAsync(_chatDb, _chatDb.ChatSessions, cancellationToken);
        if (_carFinanceDb != null)
        {
            await RewriteAsync(_carFinanceDb, _carFinanceDb.Statements, cancellationToken);
            await RewriteAsync(_carFinanceDb, _carFinanceDb.Transactions, cancellationToken);
        }

        state ??= new DataEncryptionState { Id = StateId };
        state.Enabled = _options.Enabled;
        state.ActiveKeyId = desiredKeyId;
        state.SchemaVersion = CurrentSchemaVersion;
        state.AppliedAtUtc = DateTime.UtcNow;
        if (_authDb.Entry(state).State == EntityState.Detached)
        {
            _authDb.Add(state);
        }

        await _authDb.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Completed the startup data-at-rest encryption rewrite for schema version {SchemaVersion}.",
            CurrentSchemaVersion);
    }

    private static async Task RewriteAsync<TEntity>(
        DbContext context,
        IQueryable<TEntity> query,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        var entities = await query.ToListAsync(cancellationToken);
        foreach (var entity in entities)
        {
            MarkEncryptedPropertiesModified(context, entity);
        }

        await context.SaveChangesAsync(cancellationToken);
        context.ChangeTracker.Clear();
    }

    private static void MarkEncryptedPropertiesModified(DbContext context, object entity)
    {
        var entry = context.Entry(entity);
        foreach (var property in entity.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (property.GetCustomAttribute<EncryptedAttribute>() is not null)
            {
                entry.Property(property.Name).IsModified = true;
            }
        }
    }
}
