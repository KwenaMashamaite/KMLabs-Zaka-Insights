using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models.Loans.CarFinance;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Context;
using KMLabs.ZakaInsights.DTOs.Loans.CarFinance;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.Application.Services;

/// <summary>Provides vehicle finance information independently of source document retention.</summary>
public sealed class CarFinanceService : ICarFinanceService
{
    private readonly CarFinanceDbContext _db;
    private readonly ICurrentUserContext _currentUser;
    private readonly IMapper _mapper;

    /// <summary>Initializes the service for querying and deleting imported car finance data.</summary>
    /// <param name="db">The finance persistence context.</param>
    /// <param name="currentUser">The authenticated user context.</param>
    /// <param name="mapper">The mapper for finance entities and response contracts.</param>
    public CarFinanceService(CarFinanceDbContext db, ICurrentUserContext currentUser, IMapper mapper)
    {
        _db = db;
        _currentUser = currentUser;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ZInCarFinanceAccount>> GetAccountsAsync(CancellationToken ct = default)
    {
        var accounts = await _db.Accounts.AsNoTracking()
            .Where(account => account.UserId == _currentUser.UserId)
            .Select(account => new
            {
                Account = account,
                Latest = account.Statements.OrderByDescending(statement => statement.PeriodEnd)
                    .ThenByDescending(statement => statement.StatementDate)
                    .ThenByDescending(statement => statement.Id).FirstOrDefault()
            })
            .ToListAsync(ct);
        return _mapper.Map<List<ZInCarFinanceAccount>>(accounts
            .Where(item => item.Latest != null)
            .Select(item => new CarFinanceAccountMappingSource(item.Account, item.Latest!))
            .ToList());
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ZInCarFinanceStatement>> GetStatementsAsync(int accountId, CancellationToken ct = default)
    {
        if (!await _db.Accounts.AnyAsync(account => account.Id == accountId && account.UserId == _currentUser.UserId, ct))
        {
            throw new KeyNotFoundException("The selected car finance agreement could not be found.");
        }

        var statements = await _db.Statements.AsNoTracking()
            .Where(statement => statement.AccountId == accountId && statement.Account.UserId == _currentUser.UserId)
            .OrderByDescending(statement => statement.PeriodEnd)
            .ThenByDescending(statement => statement.StatementDate)
            .ToListAsync(ct);
        return _mapper.Map<List<ZInCarFinanceStatement>>(statements);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ZInCarFinanceTransaction>> GetTransactionsAsync(int statementId, CancellationToken ct = default)
    {
        if (!await _db.Statements.AnyAsync(statement => statement.Id == statementId && statement.Account.UserId == _currentUser.UserId, ct))
        {
            throw new KeyNotFoundException("The selected car finance statement could not be found.");
        }

        var transactions = await _db.Transactions.AsNoTracking()
            .Where(row => row.StatementId == statementId && row.Statement.Account.UserId == _currentUser.UserId)
            .OrderBy(row => row.Sequence)
            .ToListAsync(ct);
        return _mapper.Map<List<ZInCarFinanceTransaction>>(transactions);
    }

    /// <inheritdoc />
    public async Task DeleteUserDataAsync(string userId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User identifier is required.", nameof(userId));
        }

        await _db.Accounts.Where(account => account.UserId == userId).ExecuteDeleteAsync(ct);
    }
}
