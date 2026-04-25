using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Core.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public class DiscoveryBankService : IDiscoveryBankService
    {
        private readonly IStatementImportService _statementImportService;
        private readonly DiscoveryBankDbContext _db;
        private readonly ILogger<DiscoveryBankService> _logger;

        public DiscoveryBankService(
            IStatementImportService statementImportService,
            DiscoveryBankDbContext db,
            ILogger<DiscoveryBankService> logger)
        {
            _statementImportService = statementImportService;
            _db = db;
            _logger = logger;
        }

        /// <inheritdoc />
        public Task ImportStatementAsync(Stream stream, CancellationToken ct = default)
        {
            _logger.LogDebug("Importing Discovery PDF statement.");

            return _statementImportService.ImportAsync(
                StatementProvider.Discovery,
                DiscoveryStatementImportType.Pdf,
                stream,
                ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<DiscoveryBankTransaction>> GetTransactionsByAccountNumberAsync(
            string accountNumber,
            CancellationToken ct = default)
        {
            _logger.LogDebug("Getting Discovery Bank transactions for account number {AccountNumber}.", accountNumber);

            var requestedAccountNumber = accountNumber.Trim();

            return await _db.Transactions
                .AsNoTracking()
                .Where(transaction => transaction.Statement.Account.AccountNumber == requestedAccountNumber)
                .OrderBy(transaction => transaction.Date)
                .ThenBy(transaction => transaction.Id)
                .Select(transaction => new DiscoveryBankTransaction(
                    transaction.Date,
                    transaction.Type,
                    transaction.CardNumberMasked,
                    transaction.Details,
                    transaction.Amount,
                    transaction.IsCredit))
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<DiscoveryBankTransaction>> GetTransactionsByAccountTypeAsync(
            string accountType,
            CancellationToken ct = default)
        {
            _logger.LogDebug("Getting Discovery Bank transactions for account type {AccountType}.", accountType);

            if (!TryParseAccountType(accountType, out var parsedAccountType))
            {
                return Array.Empty<DiscoveryBankTransaction>();
            }

            return await _db.Transactions
                .AsNoTracking()
                .Where(transaction =>
                    transaction.Statement.Account.AccountType == parsedAccountType)
                .OrderBy(transaction => transaction.Date)
                .ThenBy(transaction => transaction.Id)
                .Select(transaction => new DiscoveryBankTransaction(
                    transaction.Date,
                    transaction.Type,
                    transaction.CardNumberMasked,
                    transaction.Details,
                    transaction.Amount,
                    transaction.IsCredit))
                .ToListAsync(ct);
        }

        private static bool TryParseAccountType(string accountType, out DiscoveryAccountType parsedAccountType)
        {
            var normalized = accountType
                .Trim()
                .Replace(" ", string.Empty)
                .Replace("-", string.Empty)
                .Replace("_", string.Empty);

            return Enum.TryParse(normalized, ignoreCase: true, out parsedAccountType);
        }
    }
}
