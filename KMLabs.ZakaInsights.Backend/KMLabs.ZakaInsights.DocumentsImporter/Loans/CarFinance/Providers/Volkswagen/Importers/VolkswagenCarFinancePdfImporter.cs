using System.Data;
using AutoMapper;
using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Context;
using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Entities;
using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Models;
using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Providers.Volkswagen.Parser;
using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Providers.Volkswagen.Reader;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Providers.Volkswagen.Importers;

/// <summary>Processes Volkswagen Financial Services PDF statements into owner-specific finance records.</summary>
internal sealed class VolkswagenCarFinancePdfImporter : ICarFinanceStatementImporter
{
    private readonly CarFinanceDbContext _db;
    private readonly VolkswagenCarFinancePdfReader _reader;
    private readonly VolkswagenCarFinancePdfParser _parser;
    private readonly IMapper _mapper;

    /// <summary>The stable provider identifier for Volkswagen Financial Services statement imports.</summary>
    public const string ProviderKey = "volkswagen-financial-services";
    /// <inheritdoc />
    public string Provider => ProviderKey;

    /// <summary>Initializes the Volkswagen statement importer.</summary>
    /// <param name="db">The vehicle finance persistence context.</param>
    /// <param name="reader">The provider PDF row reader.</param>
    /// <param name="parser">The parser for provider statement data.</param>
    /// <param name="mapper">The mapper for parsed statements and persistence entities.</param>
    public VolkswagenCarFinancePdfImporter(CarFinanceDbContext db, VolkswagenCarFinancePdfReader reader,
        VolkswagenCarFinancePdfParser parser, IMapper mapper)
    {
        _db = db;
        _reader = reader;
        _parser = parser;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<int> ImportAsync(Stream stream, string userId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("An authenticated user is required.", nameof(userId));
        }

        CarFinanceStatementImport parsed;
        try
        {
            parsed = _parser.Parse(_reader.Read(stream, ct));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (StatementImportValidationException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new StatementImportValidationException("The PDF could not be read as a Volkswagen Financial Services car finance statement.");
        }

        return await ImportParsedAsync(parsed, userId, ct);
    }

    /// <summary>Persists a validated finance statement and its activity for the specified owner.</summary>
    /// <param name="parsed">The validated provider statement data.</param>
    /// <param name="userId">The identifier of the owner of the finance agreement.</param>
    /// <param name="ct">A token used to cancel the import.</param>
    /// <returns>The identifier of the persisted or identical existing statement.</returns>
    /// <remarks>Agreement matching and statement persistence occur in a serializable transaction. Conflicting invoices and overlapping periods are rejected.</remarks>
    /// <exception cref="StatementImportValidationException">A conflicting invoice or overlapping statement period already exists.</exception>
    internal async Task<int> ImportParsedAsync(CarFinanceStatementImport parsed, string userId, CancellationToken ct = default)
    {
        // The serializable transaction prevents simultaneous imports from accepting overlapping periods.
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var account = await _db.Accounts.SingleOrDefaultAsync(item =>
            item.UserId == userId && item.Provider == ProviderKey && item.AccountNumber == parsed.AccountNumber, ct);
        if (account == null)
        {
            account = new CarFinanceAccount
            {
                UserId = userId,
                Provider = ProviderKey,
                AccountNumber = parsed.AccountNumber,
                CreatedAtUtc = DateTime.UtcNow
            };
            _db.Accounts.Add(account);
        }
        else
        {
            var duplicate = await _db.Statements.Include(item => item.Transactions)
                .SingleOrDefaultAsync(item => item.AccountId == account.Id && item.InvoiceNumber == parsed.InvoiceNumber, ct);
            if (duplicate != null)
            {
                if (!IsSame(duplicate, parsed))
                {
                    throw new StatementImportValidationException("A different statement with this invoice number has already been imported.");
                }

                await transaction.CommitAsync(ct);
                return duplicate.Id;
            }

            var overlap = await _db.Statements.AnyAsync(item => item.AccountId == account.Id &&
                item.PeriodStart <= parsed.PeriodEnd && item.PeriodEnd >= parsed.PeriodStart, ct);
            if (overlap)
            {
                throw new StatementImportValidationException("This statement overlaps an already imported car finance statement. Import a non-overlapping period.");
            }
        }

        var statement = _mapper.Map<CarFinanceStatement>(parsed);
        statement.Account = account;
        statement.UploadedAtUtc = DateTime.UtcNow;
        var sequence = 0;
        foreach (var row in statement.Transactions)
        {
            row.Sequence = ++sequence;
        }

        _db.Statements.Add(statement);
        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return statement.Id;
    }

    private static bool IsSame(CarFinanceStatement existing, CarFinanceStatementImport parsed)
    {
        return existing.PeriodStart == parsed.PeriodStart && existing.PeriodEnd == parsed.PeriodEnd &&
            existing.StatementDate == parsed.StatementDate && existing.CommencedOn == parsed.CommencedOn &&
            existing.ExpiryDate == parsed.ExpiryDate && existing.OriginalTermMonths == parsed.OriginalTermMonths &&
            existing.RemainingInstalments == parsed.RemainingInstalments && existing.OriginalCapital == parsed.OriginalCapital &&
            existing.OutstandingCapital == parsed.OutstandingCapital && existing.ActualContractBalance == parsed.ActualContractBalance &&
            existing.InstalmentAmount == parsed.InstalmentAmount && existing.Frequency == parsed.Frequency &&
            existing.BalloonResidual == parsed.BalloonResidual && existing.AdvanceAmount == parsed.AdvanceAmount &&
            existing.ArrearAmount == parsed.ArrearAmount && existing.InstalmentDueDate == parsed.InstalmentDueDate &&
            existing.InstalmentDueAmount == parsed.InstalmentDueAmount && existing.AmountDue == parsed.AmountDue &&
            existing.PaymentsReceived == parsed.PaymentsReceived && existing.Interest == parsed.Interest &&
            existing.Fees == parsed.Fees && existing.OpeningBalance == parsed.OpeningBalance &&
            existing.VehicleDescription == parsed.VehicleDescription && existing.RegistrationNumber == parsed.RegistrationNumber &&
            existing.Transactions.OrderBy(row => row.Sequence)
                .Select(row => new CarFinanceTransactionImport(row.Date, row.Description, row.Amount, row.IsCredit, row.Balance))
                .SequenceEqual(parsed.Transactions);
    }
}
