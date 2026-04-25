using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Core.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public class CapitecBankService : ICapitecBankService
    {
        private readonly IStatementImportService _statementImportService;
        private readonly CapitecBankDbContext _db;
        private readonly ILogger<CapitecBankService> _logger;

        public CapitecBankService(
            IStatementImportService statementImportService,
            CapitecBankDbContext db,
            ILogger<CapitecBankService> logger)
        {
            _statementImportService = statementImportService;
            _db = db;
            _logger = logger;
        }

        /// <inheritdoc />
        public Task ImportStatementAsync(Stream stream, CancellationToken ct = default)
        {
            _logger.LogDebug("Importing Capitec PDF statement.");

            return _statementImportService.ImportAsync(
                StatementProvider.Capitec,
                CapitecStatementImportType.Pdf,
                stream,
                ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<CapitecBankTransaction>> GetTransactionsByAccountNumberAsync(
            string accountNumber,
            CancellationToken ct = default)
        {
            _logger.LogDebug("Getting Capitec transactions for account number {AccountNumber}.", accountNumber);

            return await _db.Transactions
                .AsNoTracking()
                .Where(transaction => transaction.Statement.Account.AccountNumber == accountNumber.Trim())
                .OrderBy(transaction => transaction.Date)
                .ThenBy(transaction => transaction.Id)
                .Select(transaction => new CapitecBankTransaction(
                    transaction.Date,
                    transaction.Description,
                    transaction.Classification.Name,
                    transaction.MoneyIn,
                    transaction.MoneyOut,
                    transaction.Fee,
                    transaction.Balance))
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<CapitecBankTransaction>> GetTransactionsByAccountTypeAsync(
            string accountType,
            CancellationToken ct = default) 
        {
            _logger.LogDebug("Getting Capitec transactions for account type {AccountType}.", accountType);

            return await _db.Transactions
                .AsNoTracking()
                .Where(transaction => transaction.Statement.Account.AccountType.Name == accountType.Trim())
                .OrderBy(transaction => transaction.Date)
                .ThenBy(transaction => transaction.Id)
                .Select(transaction => new CapitecBankTransaction(
                    transaction.Date,
                    transaction.Description,
                    transaction.Classification.Name,
                    transaction.MoneyIn,
                    transaction.MoneyOut,
                    transaction.Fee,
                    transaction.Balance))
                .ToListAsync(ct);
        }
    }
}
