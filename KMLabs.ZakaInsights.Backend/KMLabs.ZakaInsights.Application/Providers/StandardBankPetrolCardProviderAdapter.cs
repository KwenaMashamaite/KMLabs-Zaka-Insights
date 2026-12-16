using AutoMapper;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Context;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Enums;
using KMLabs.ZakaInsights.DTOs.Benefits;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.Application.Providers;

/// <summary>
/// Adapts the Standard Bank petrol-card store to the provider-neutral benefits contract.
/// </summary>
internal sealed class StandardBankPetrolCardProviderAdapter : IPetrolCardProviderAdapter
{
    /// <inheritdoc />
    public Task<T> InWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct) =>
        KMLabs.ZakaInsights.Application.Services.ApplicationWriteTransaction.RunAsync(_db, write, isApplied, ct);

    private readonly ICurrentUserContext _currentUserContext;
    private readonly StandardBankPetrolCardDbContext _db;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="StandardBankPetrolCardProviderAdapter"/> class.
    /// </summary>
    /// <param name="currentUserContext">The current user context.</param>
    /// <param name="db">The Standard Bank provider-owned data context.</param>
    /// <param name="mapper">The mapper used to project provider entities.</param>
    public StandardBankPetrolCardProviderAdapter(
        ICurrentUserContext currentUserContext,
        StandardBankPetrolCardDbContext db,
        IMapper mapper)
    {
        _currentUserContext = currentUserContext;
        _db = db;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public BenefitProvider Provider => BenefitProvider.StandardBank;

    /// <inheritdoc />
    public Enum ImportType => StandardBankPetrolCardImportType.Pdf;

    /// <inheritdoc />
    public async Task<IReadOnlyList<PetrolCardBenefit>> GetPetrolCardsAsync(CancellationToken ct)
    {
        var cards = await _db.PetrolCards
            .AsNoTracking()
            .Include(card => card.Statements)
                .ThenInclude(statement => statement.Vehicle)
            .Include(card => card.Statements)
                .ThenInclude(statement => statement.Usage)
            .Include(card => card.Statements)
                .ThenInclude(statement => statement.Transactions)
            .Where(card => card.UserId == _currentUserContext.UserId)
            .OrderBy(card => card.Id)
            .ToListAsync(ct);

        foreach (var card in cards)
        {
            card.Statements = card.Statements
                .OrderByDescending(statement => statement.StatementMonth)
                .ToList();
            foreach (var statement in card.Statements)
            {
                statement.Transactions = statement.Transactions
                    .OrderByDescending(transaction => transaction.TransactionDate)
                    .ThenByDescending(transaction => transaction.TransactionTime)
                    .ThenByDescending(transaction => transaction.Id)
                    .ToList();
            }
        }

        var providerName = BenefitProviderNameFormatter.Format(Provider);
        return cards
            .Select(card => _mapper.Map<PetrolCardBenefit>(
                new StandardBankPetrolCardSource(providerName, card)))
            .ToList();
    }

    /// <inheritdoc />
    public async Task UpdateLimitAsync(int petrolCardId, decimal companyLimit, CancellationToken ct)
    {
        var card = await _db.PetrolCards
            .Where(item => item.UserId == _currentUserContext.UserId)
            .SingleOrDefaultAsync(item => item.Id == petrolCardId, ct)
            ?? throw new KeyNotFoundException("The petrol card could not be found.");

        card.CompanyLimit = companyLimit;
        card.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public Task<DateTime> GetStatementMonthAsync(int statementId, CancellationToken ct)
    {
        return _db.Statements
            .Include(statement => statement.PetrolCard)
            .Where(statement => statement.PetrolCard.UserId == _currentUserContext.UserId)
            .Where(statement => statement.Id == statementId)
            .Select(statement => statement.StatementMonth)
            .SingleAsync(ct);
    }

    /// <inheritdoc />
    public async Task LinkDocumentAsync(int statementId, int documentId, CancellationToken ct)
    {
        var statement = await _db.Statements
            .Include(item => item.PetrolCard)
            .Where(item => item.PetrolCard.UserId == _currentUserContext.UserId)
            .SingleAsync(item => item.Id == statementId, ct);

        statement.DocumentId = documentId;
        await _db.SaveChangesAsync(ct);
    }
}
