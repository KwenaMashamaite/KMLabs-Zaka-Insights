using System.Transactions;
using AutoMapper;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Banking.Discovery;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Savings;
using KMLabs.ZakaInsights.DTOs.Statements;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using DiscoveryCreditCardStatement = KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities.DiscoveryCreditCardStatement;
using DiscoverySavingsAccountStatement = KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities.DiscoverySavingsAccountStatement;
using DiscoveryCategoryOverrideRuleEntity = KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities.DiscoveryTransactionCategoryOverrideRule;
using DiscoveryNameRuleEntity = KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities.DiscoveryTransactionNameRule;
using DiscoveryTransactionEntity = KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities.DiscoveryTransaction;
using DiscoveryTransactionType = KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities.DiscoveryTransactionType;
using ImporterStatementImportOptions = KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models.StatementImportOptions;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public class DiscoveryBankService : IDiscoveryBankService
    {
        /// <inheritdoc />
        public Task<T> InWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct) =>
            KMLabs.ZakaInsights.Application.Services.ApplicationWriteTransaction.RunAsync(_db, write, isApplied, ct);

        private readonly IStatementImportService _statementImportService;
        private readonly DiscoveryBankDbContext _db;
        private readonly ILogger<DiscoveryBankService> _logger;
        private readonly ICurrentUserContext _currentUser;
        private readonly IMapper _mapper;

        /// <summary>
        /// Creates a new Discovery Bank service.
        /// </summary>
        /// <param name="statementImportService">The statement import service.</param>
        /// <param name="db">The Discovery Bank data context.</param>
        /// <param name="logger">The logger used for Discovery Bank diagnostics.</param>
        /// <param name="currentUser">The signed-in user context.</param>
        /// <param name="mapper">The object mapper.</param>
        public DiscoveryBankService(
            IStatementImportService statementImportService,
            DiscoveryBankDbContext db,
            ILogger<DiscoveryBankService> logger,
            ICurrentUserContext currentUser,
            IMapper mapper)
        {
            _statementImportService = statementImportService;
            _db = db;
            _logger = logger;
            _currentUser = currentUser;
            _mapper = mapper;
        }

        /// <inheritdoc />
        public async Task ImportStatementAsync(
            Stream stream,
            CancellationToken ct = default)
        {
            _logger.LogDebug("Importing Discovery PDF statement.");

            await _statementImportService.ImportAsync(
                StatementProvider.Discovery,
                DiscoveryStatementImportType.Pdf,
                stream,
                _currentUser.UserId,
                options: null,
                ct);

            await ApplyFutureTransactionCategoryOverridesAsync(ct);
            await ApplyFutureTransactionNamesAsync(ct);
        }

        /// <inheritdoc />
        public async Task ImportTransactionsCsvAsync(
            Stream stream,
            string fileName,
            CancellationToken ct = default)
        {
            _logger.LogDebug("Importing Discovery CSV transactions from {FileName}.", fileName);

            await _statementImportService.ImportAsync(
                StatementProvider.Discovery,
                DiscoveryStatementImportType.Csv,
                stream,
                _currentUser.UserId,
                new ImporterStatementImportOptions(fileName),
                ct);

            await ApplyFutureTransactionCategoryOverridesAsync(ct);
            await ApplyFutureTransactionNamesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<StatementImportBatchResult> ImportStatementsAsync(
            IReadOnlyCollection<StatementImportFile> files,
            CancellationToken ct = default)
        {
            _logger.LogDebug("Importing {Count} Discovery Bank PDF statements.", files.Count);

            var results = new List<StatementImportFileResult>();

            foreach (var file in files)
            {
                try
                {
                    await using var stream = file.OpenReadStream();
                    await ImportStatementAsync(stream, ct);

                    results.Add(new StatementImportFileResult(
                        file.FileName,
                        true,
                        "Statement imported successfully."));
                }
                catch (StatementImportValidationException ex)
                {
                    results.Add(new StatementImportFileResult(file.FileName, false, ex.Message));
                }
                catch (DuplicateStatementRangeException ex)
                {
                    results.Add(new StatementImportFileResult(file.FileName, false, ex.Message));
                }
            }

            var importedCount = results.Count(result => result.Success);
            var failedCount = results.Count - importedCount;

            return new StatementImportBatchResult(
                results.Count,
                importedCount,
                failedCount,
                results);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BankAccountInfo>> GetAccountsAsync(CancellationToken ct = default)
        {
            _logger.LogDebug("Getting Discovery Bank accounts.");

            var accounts = await _db.Accounts
                .AsNoTracking()
                .Include(account => account.Statements)
                .Where(account => account.UserId == _currentUser.UserId)
                .OrderBy(account => account.AccountType)
                .ThenBy(account => account.AccountNumber)
                .ToListAsync(ct);

            return accounts.Select(account =>
            {
                var statement = account.Statements
                    .OrderByDescending(item => item.PeriodTo)
                    .ThenByDescending(item => item.Id)
                    .FirstOrDefault();
                var creditStatement = account.Statements
                    .OfType<DiscoveryCreditCardStatement>()
                    .OrderByDescending(item => item.PeriodTo)
                    .ThenByDescending(item => item.Id)
                    .FirstOrDefault();
                var savingsStatement = account.Statements
                    .OfType<DiscoverySavingsAccountStatement>()
                    .OrderByDescending(item => item.PeriodTo)
                    .ThenByDescending(item => item.Id)
                    .FirstOrDefault();

                return new BankAccountInfo(
                    account.AccountNumber,
                    account.AccountType.ToString(),
                    account.Name,
                    statement?.ClosingBalance,
                    statement?.OpeningBalance,
                    null,
                    statement?.PeriodFrom,
                    statement?.PeriodTo,
                    creditStatement?.CreditLimit,
                    creditStatement?.MinimumAmountDue,
                    creditStatement?.FullPaymentDue,
                    creditStatement?.PaymentDate,
                    savingsStatement?.NoticePeriodDays,
                    savingsStatement?.CreditInterestRatePercent,
                    StatementMonths: account.Statements
                        .Select(item => new DateTime(item.PeriodTo.Year, item.PeriodTo.Month, 1))
                        .Distinct()
                        .OrderByDescending(item => item)
                        .ToList(),
                    StatementHistory: account.Statements
                        .GroupBy(item => new DateTime(item.PeriodTo.Year, item.PeriodTo.Month, 1))
                        .Select(group =>
                        {
                            var latest = group.OrderByDescending(item => item.CreatedAtUtc).ThenByDescending(item => item.Id).First();
                            return new StatementHistoryItem(group.Key, latest.CreatedAtUtc, latest.DocumentId);
                        })
                        .OrderByDescending(item => item.Month)
                        .ToList())
                {
                    StatementCoverage = account.Statements
                        .Select(item => new StatementCoverageRange(item.PeriodFrom, item.PeriodTo, item.ClosingBalance,
                            item is DiscoveryCreditCardStatement card
                                ? Math.Max(card.CreditLimit - Math.Max(-item.ClosingBalance, 0m), 0m) : null))
                        .ToArray()
                };
            }).ToList();
        }

        /// <inheritdoc />
        public async Task<BankAccountInfo> UpdateAccountAsync(
            string accountNumber,
            string name,
            CancellationToken ct = default)
        {
            var cleanAccountNumber = Clean(accountNumber) ?? throw new InvalidOperationException("Account number is required.");
            var cleanName = Clean(name) ?? throw new InvalidOperationException("Account name is required.");
            var account = await _db.Accounts
                .SingleOrDefaultAsync(item =>
                    item.UserId == _currentUser.UserId &&
                    item.AccountNumber == cleanAccountNumber, ct)
                ?? throw new InvalidOperationException("The selected account could not be found.");

            account.Name = cleanName;
            await _db.SaveChangesAsync(ct);

            return new BankAccountInfo(
                account.AccountNumber,
                account.AccountType.ToString(),
                account.Name);
        }

        /// <inheritdoc />
        public async Task DeleteAccountAsync(string accountNumber, CancellationToken ct = default)
        {
            var cleanAccountNumber = Clean(accountNumber) ?? throw new InvalidOperationException("Account number is required.");
            if (Transaction.Current != null)
            {
                await DeleteAccountCoreAsync(cleanAccountNumber, ct);
                return;
            }

            await using var transaction = await _db.Database.BeginTransactionAsync(ct);
            try
            {
                await DeleteAccountCoreAsync(cleanAccountNumber, ct);
                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        }

        private async Task DeleteAccountCoreAsync(string accountNumber, CancellationToken ct)
        {
            var account = await _db.Accounts.SingleOrDefaultAsync(item =>
                item.UserId == _currentUser.UserId && item.AccountNumber == accountNumber, ct)
                ?? throw new InvalidOperationException("The selected account could not be found.");
            var statementIds = await _db.Statements.Where(item => item.AccountId == account.Id).Select(item => item.Id).ToListAsync(ct);
            if (statementIds.Count > 0)
            {
                await _db.Transactions.Where(item => statementIds.Contains(item.StatementId)).ExecuteDeleteAsync(ct);
                var statements = await _db.Statements.Where(item => statementIds.Contains(item.Id)).ToListAsync(ct);
                _db.Statements.RemoveRange(statements);
                await _db.SaveChangesAsync(ct);
            }
            _db.Accounts.Remove(account);
            await _db.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task DeleteStatementAsync(
            string accountNumber,
            DateTime statementMonth,
            CancellationToken ct = default)
        {
            var cleanAccountNumber = Clean(accountNumber) ?? throw new InvalidOperationException("Account number is required.");
            var monthStart = new DateTime(statementMonth.Year, statementMonth.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var monthEnd = monthStart.AddMonths(1);

            var account = await _db.Accounts
                .AsNoTracking()
                .SingleOrDefaultAsync(item =>
                    item.UserId == _currentUser.UserId &&
                    item.AccountNumber == cleanAccountNumber, ct)
                ?? throw new InvalidOperationException("The selected account could not be found.");

            var statementIds = await _db.Statements
                .Where(item =>
                    item.AccountId == account.Id &&
                    item.PeriodTo >= monthStart &&
                    item.PeriodTo < monthEnd)
                .Select(item => item.Id)
                .ToListAsync(ct);

            if (statementIds.Count == 0)
                throw new InvalidOperationException("The selected statement could not be found.");

            await using var transaction = await _db.Database.BeginTransactionAsync(ct);
            try
            {
                await _db.Transactions
                    .Where(item => statementIds.Contains(item.StatementId))
                    .ExecuteDeleteAsync(ct);

                var statements = await _db.Statements
                    .Where(item => statementIds.Contains(item.Id))
                    .ToListAsync(ct);
                _db.Statements.RemoveRange(statements);
                await _db.SaveChangesAsync(ct);

                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        }

        /// <inheritdoc />
        public async Task<BankCreditUtilizationInfo> GetCreditUtilizationAsync(
            string accountNumber,
            CancellationToken ct = default)
        {
            var cleanAccountNumber = Clean(accountNumber) ?? throw new InvalidOperationException("Account number is required.");
            var account = await _db.Accounts
                .AsNoTracking()
                .Include(item => item.Statements)
                .ThenInclude(statement => statement.Transactions)
                .SingleOrDefaultAsync(item =>
                    item.UserId == _currentUser.UserId && item.AccountNumber == cleanAccountNumber, ct)
                ?? throw new InvalidOperationException("The selected account could not be found.");

            if (account.AccountType != DiscoveryAccountType.CreditCard)
                throw new InvalidOperationException("Credit utilization is only available for credit accounts.");

            var statements = await _db.CreditCardStatements
                .AsNoTracking()
                .Include(statement => statement.Transactions)
                .Where(statement => statement.AccountId == account.Id)
                .OrderBy(statement => statement.PeriodTo)
                .ThenBy(statement => statement.Id)
                .ToListAsync(ct);

            var latestStatement = statements
                .OrderByDescending(item => item.PeriodTo)
                .ThenByDescending(item => item.Id)
                .FirstOrDefault()
                ?? throw new InvalidOperationException("A credit statement is required to calculate utilization.");

            var points = BuildDiscoveryTransactionUtilizationPoints(statements, latestStatement.CreditLimit);

            return new BankCreditUtilizationInfo(latestStatement.CreditLimit, account.UtilizationTargetPercent, points);
        }

        /// <inheritdoc />
        public async Task SetCreditUtilizationTargetAsync(
            string accountNumber,
            decimal targetPercent,
            CancellationToken ct = default)
        {
            ValidateUtilizationTarget(targetPercent);
            var cleanAccountNumber = Clean(accountNumber) ?? throw new InvalidOperationException("Account number is required.");
            var account = await _db.Accounts.SingleOrDefaultAsync(item =>
                item.UserId == _currentUser.UserId && item.AccountNumber == cleanAccountNumber, ct)
                ?? throw new InvalidOperationException("The selected account could not be found.");
            if (account.AccountType != DiscoveryAccountType.CreditCard)
                throw new InvalidOperationException("Utilization targets can only be set for credit accounts.");
            account.UtilizationTargetPercent = targetPercent;
            await _db.SaveChangesAsync(ct);
        }

        private static void ValidateUtilizationTarget(decimal targetPercent)
        {
            if (targetPercent <= 0m || targetPercent > 100m)
                throw new InvalidOperationException("The utilization target must be greater than 0% and no more than 100%.");
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<SavingsAccountInfo>> GetSavingsAccountsAsync(CancellationToken ct = default)
        {
            _logger.LogDebug("Getting Discovery Bank savings accounts.");

            return await _db.Accounts
                .AsNoTracking()
                .Where(account =>
                    account.UserId == _currentUser.UserId &&
                    account.AccountType == DiscoveryAccountType.SavingsAccount)
                .OrderBy(account => account.Name)
                .ThenBy(account => account.AccountNumber)
                .Select(account => new SavingsAccountInfo(
                    "Discovery Bank",
                    account.AccountNumber,
                    account.AccountType.ToString(),
                    account.Name,
                    account.Name,
                    account.Statements
                        .OrderByDescending(statement => statement.PeriodTo)
                        .ThenByDescending(statement => statement.Id)
                        .Select(statement => statement.ClosingBalance)
                        .FirstOrDefault()))
                .ToListAsync(ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<DiscoveryBankTransaction>> GetTransactionsAsync(
            DiscoveryBankTransactionFilter filter,
            CancellationToken ct = default)
        {
            _logger.LogDebug("Getting Discovery Bank transactions.");

            filter ??= new DiscoveryBankTransactionFilter();

            var accountType = Clean(filter.AccountType);
            if (accountType != null &&
                !TryParseAccountType(accountType, out _))
            {
                return Array.Empty<DiscoveryBankTransaction>();
            }

            var query = BuildQuery(filter);
            var transactions = await query
                .Include(transaction => transaction.Statement)
                .ThenInclude(statement => statement.Account)
                .Include(transaction => transaction.SplitTransactions)
                .ToListAsync(ct);

            return ApplySort(
                    ApplyMonetaryFilters(transactions, filter),
                    filter.Sort ?? new DiscoveryBankTransactionSort())
                .Select(_mapper.Map<DiscoveryBankTransaction>)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<DiscoveryBankTransaction>> GetTransactionSplitAsync(
            int transactionId,
            CancellationToken ct = default)
        {
            var userId = _currentUser.UserId;
            var ownedTransactions = _db.Transactions
                .AsNoTracking()
                .Where(transaction => transaction.Statement.Account.UserId == userId);
            var parentId = await ownedTransactions
                .Where(transaction => transaction.Id == transactionId)
                .Select(transaction => (int?)(transaction.ParentTransactionId ?? transaction.Id))
                .SingleOrDefaultAsync(ct);
            if (parentId is null)
            {
                return [];
            }

            var records = await ownedTransactions
                .Where(transaction => transaction.Id == parentId || transaction.ParentTransactionId == parentId)
                .Include(transaction => transaction.Statement)
                    .ThenInclude(statement => statement.Account)
                .Include(transaction => transaction.TransactionType)
                .Include(transaction => transaction.SplitTransactions.Where(child => child.Statement.Account.UserId == userId))
                .OrderBy(transaction => transaction.ParentTransactionId.HasValue)
                .ThenBy(transaction => transaction.Id)
                .ToListAsync(ct);

            return records.Select(_mapper.Map<DiscoveryBankTransaction>).ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<DiscoveryBankTransaction>> SaveTransactionSplitAsync(
            int transactionId,
            IReadOnlyList<SaveZInTransactionSplitChildRequest> children,
            CancellationToken ct = default,
            bool expectUnsplit = false)
        {
            var parent = await _db.Transactions
                .Include(transaction => transaction.Statement)
                    .ThenInclude(statement => statement.Account)
                .Include(transaction => transaction.SplitTransactions)
                .SingleOrDefaultAsync(transaction =>
                    transaction.Id == transactionId &&
                    transaction.Statement.Account.UserId == _currentUser.UserId, ct)
                ?? throw new InvalidOperationException("The selected transaction could not be found.");

            TransactionSplitValidator.EnsureCanSplit(parent.ParentTransactionId);
            if (expectUnsplit && parent.SplitTransactions.Count > 0)
            {
                throw new TransactionSplitConflictException();
            }

            var validatedChildren = TransactionSplitValidator.Validate(Math.Abs(parent.Amount), children);
            var categories = await ResolveSplitCategoriesAsync(validatedChildren, ct);

            if (parent.SplitTransactions.Count > 0)
                _db.Transactions.RemoveRange(parent.SplitTransactions);

            var created = validatedChildren.Select(child => new DiscoveryTransactionEntity
            {
                StatementId = parent.StatementId,
                ParentTransactionId = parent.Id,
                Date = parent.Date,
                CardNumberMasked = parent.CardNumberMasked,
                TransactionTypeId = categories[child.Category].Id,
                TransactionType = categories[child.Category],
                Type = categories[child.Category].Name,
                Details = child.Description,
                ImportSource = parent.ImportSource,
                Amount = child.Amount,
                IsCredit = parent.IsCredit
            }).ToList();

            _db.Transactions.AddRange(created);
            await _db.SaveChangesAsync(ct);

            foreach (var child in created)
                child.Statement = parent.Statement;

            return created.Select(_mapper.Map<DiscoveryBankTransaction>).ToList();
        }

        /// <inheritdoc />
        public async Task<DiscoveryBankTransaction> UpdateSplitTransactionAsync(
            int transactionId,
            UpdateZInSplitTransactionRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var child = await _db.Transactions
                .Include(transaction => transaction.Statement)
                    .ThenInclude(statement => statement.Account)
                .Include(transaction => transaction.ParentTransaction!)
                    .ThenInclude(parent => parent.SplitTransactions)
                        .ThenInclude(splitTransaction => splitTransaction.TransactionType)
                .SingleOrDefaultAsync(transaction =>
                    transaction.Id == transactionId &&
                    transaction.Statement.Account.UserId == _currentUser.UserId, ct)
                ?? throw new InvalidOperationException("The selected transaction could not be found.");

            if (child.ParentTransaction == null)
                throw new InvalidOperationException("Only a split child transaction can be edited with this operation.");

            var orderedChildren = child.ParentTransaction.SplitTransactions.OrderBy(transaction => transaction.Id).ToList();
            var validated = TransactionSplitValidator.Validate(
                Math.Abs(child.ParentTransaction.Amount),
                orderedChildren.Select(transaction => transaction.Id == child.Id
                    ? new SaveZInTransactionSplitChildRequest(request.Description, request.Amount, request.Category)
                    : new SaveZInTransactionSplitChildRequest(
                        transaction.DetailsOverride ?? transaction.Details,
                        Math.Abs(transaction.Amount),
                        transaction.TypeOverride ?? transaction.Type))
                    .ToList());
            var updatedValues = validated[orderedChildren.FindIndex(transaction => transaction.Id == child.Id)];
            var categories = await ResolveSplitCategoriesAsync([updatedValues], ct);
            var category = categories[updatedValues.Category];

            child.Details = updatedValues.Description;
            child.DetailsOverride = null;
            child.TransactionTypeId = category.Id;
            child.TransactionType = category;
            child.Type = category.Name;
            child.TypeOverride = null;
            child.Amount = updatedValues.Amount;

            await _db.SaveChangesAsync(ct);
            return _mapper.Map<DiscoveryBankTransaction>(child);
        }

        /// <inheritdoc />
        public async Task<DiscoveryBankTransaction> RevertTransactionSplitAsync(
            int transactionId,
            CancellationToken ct = default)
        {
            var parent = await _db.Transactions
                .Include(transaction => transaction.Statement)
                    .ThenInclude(statement => statement.Account)
                .Include(transaction => transaction.SplitTransactions)
                .SingleOrDefaultAsync(transaction =>
                    transaction.Id == transactionId &&
                    transaction.Statement.Account.UserId == _currentUser.UserId, ct)
                ?? throw new InvalidOperationException("The selected transaction could not be found.");

            if (parent.ParentTransactionId.HasValue)
                throw new InvalidOperationException("Select the imported parent transaction to revert its split.");
            if (parent.SplitTransactions.Count < 2)
                throw new InvalidOperationException("The selected transaction is not split.");

            _db.Transactions.RemoveRange(parent.SplitTransactions);
            parent.SplitTransactions.Clear();
            await _db.SaveChangesAsync(ct);
            return _mapper.Map<DiscoveryBankTransaction>(parent);
        }

        /// <inheritdoc />
        public async Task<DiscoveryBankTransaction> UpdateTransactionDescriptionOverrideAsync(
            int transactionId,
            string descriptionOverride,
            bool applyToMatchingTransactions = false,
            CancellationToken ct = default)
        {
            var cleanDescription = Clean(descriptionOverride)
                ?? throw new InvalidOperationException("Description is required.");
            var transaction = await GetEditableTransactionAsync(transactionId, ct);

            var descriptionOverrideValue = string.Equals(
                transaction.Details,
                cleanDescription,
                StringComparison.Ordinal)
                    ? null
                    : cleanDescription;

            if (applyToMatchingTransactions)
            {
                await UpdateMatchingTransactionDescriptionOverridesAsync(
                    transaction.Details,
                    transaction.Type,
                    descriptionOverrideValue,
                    ct);
            }

            transaction.DetailsOverride = descriptionOverrideValue;
            await _db.SaveChangesAsync(ct);
            return _mapper.Map<DiscoveryBankTransaction>(transaction);
        }

        /// <inheritdoc />
        public async Task<DiscoveryBankTransaction> ClearTransactionDescriptionOverrideAsync(
            int transactionId,
            bool applyToMatchingTransactions = false,
            CancellationToken ct = default)
        {
            var transaction = await GetEditableTransactionAsync(transactionId, ct);

            if (applyToMatchingTransactions)
            {
                await UpdateMatchingTransactionDescriptionOverridesAsync(
                    transaction.Details,
                    transaction.Type,
                    null,
                    ct);
            }

            transaction.DetailsOverride = null;
            await _db.SaveChangesAsync(ct);
            return _mapper.Map<DiscoveryBankTransaction>(transaction);
        }

        /// <inheritdoc />
        public async Task<DiscoveryBankTransaction> UpdateTransactionNameAsync(
            int transactionId,
            string name,
            bool applyToMatchingTransactions = false,
            bool applyToFutureTransactions = false,
            CancellationToken ct = default)
        {
            var cleanName = Clean(name)
                ?? throw new InvalidOperationException("Transaction name is required.");
            var transaction = await GetEditableTransactionAsync(transactionId, ct);

            if (applyToMatchingTransactions)
            {
                await UpdateMatchingTransactionNamesAsync(transaction.Details, cleanName, ct);
            }

            transaction.NameOverride = cleanName;
            await SaveTransactionNameRuleAsync(
                transaction.Id,
                transaction.Details,
                cleanName,
                applyToMatchingTransactions,
                applyToFutureTransactions,
                ct);

            await _db.SaveChangesAsync(ct);
            return _mapper.Map<DiscoveryBankTransaction>(transaction);
        }

        /// <inheritdoc />
        public async Task<string> CreateTransactionCategoryAsync(
            string category,
            CancellationToken ct = default)
        {
            var cleanCategory = Clean(category)
                ?? throw new InvalidOperationException("Category is required.");
            var matchingCategory = await _db.TransactionTypes
                .Where(type =>
                    type.UserId == _currentUser.UserId &&
                    type.Name == cleanCategory)
                .FirstOrDefaultAsync(ct);

            if (matchingCategory != null)
            {
                return matchingCategory.Name;
            }

            matchingCategory = new DiscoveryTransactionType
            {
                Name = cleanCategory,
                UserId = _currentUser.UserId
            };
            _db.TransactionTypes.Add(matchingCategory);
            await _db.SaveChangesAsync(ct);

            return matchingCategory.Name;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ZInProviderCategory>> GetCustomTransactionCategoriesAsync(
            CancellationToken ct = default)
        {
            return await _db.TransactionTypes
                .AsNoTracking()
                .Where(type =>
                    type.UserId == _currentUser.UserId &&
                    !type.Transactions.Any(transaction => transaction.ParentTransactionId == null))
                .OrderBy(type => type.Name)
                .Select(type => new ZInProviderCategory(type.Id, type.Name))
                .ToListAsync(ct);
        }

        /// <inheritdoc />
        public async Task<ZInProviderCategory> UpdateCustomTransactionCategoryAsync(
            int categoryId,
            string category,
            CancellationToken ct = default)
        {
            var cleanCategory = Clean(category)
                ?? throw new InvalidOperationException("Category is required.");
            var transactionType = await GetCustomTransactionCategoryAsync(categoryId, ct);
            var originalName = transactionType.Name;

            var duplicateExists = await _db.TransactionTypes
                .AnyAsync(item =>
                    item.Id != categoryId &&
                    item.UserId == _currentUser.UserId &&
                    item.Name == cleanCategory,
                    ct);
            if (duplicateExists)
            {
                throw new InvalidOperationException("A category with this name already exists.");
            }

            if (!string.Equals(originalName, cleanCategory, StringComparison.Ordinal))
            {
                var transactions = await _db.Transactions
                    .Where(transaction =>
                        transaction.Statement.Account.UserId == _currentUser.UserId &&
                        transaction.TypeOverride == originalName)
                    .ToListAsync(ct);
                foreach (var transaction in transactions)
                {
                    transaction.TypeOverride = cleanCategory;
                }

                var rules = await _db.TransactionCategoryOverrideRules
                    .Where(rule =>
                        rule.UserId == _currentUser.UserId &&
                        rule.OverrideCategory == originalName)
                    .ToListAsync(ct);
                foreach (var rule in rules)
                {
                    rule.OverrideCategory = cleanCategory;
                }

                transactionType.Name = cleanCategory;
                await _db.SaveChangesAsync(ct);
            }

            return new ZInProviderCategory(transactionType.Id, transactionType.Name);
        }

        /// <inheritdoc />
        public async Task DeleteCustomTransactionCategoryAsync(
            int categoryId,
            CancellationToken ct = default)
        {
            var transactionType = await GetCustomTransactionCategoryAsync(categoryId, ct);
            var isUsedBySplit = await _db.Transactions.AnyAsync(
                transaction =>
                    transaction.TransactionTypeId == categoryId &&
                    transaction.ParentTransactionId != null &&
                    transaction.Statement.Account.UserId == _currentUser.UserId,
                ct);
            if (isUsedBySplit)
            {
                throw new InvalidOperationException(
                    "This category is used by a split transaction. Change those split items before deleting it.");
            }

            var transactions = await _db.Transactions
                .Where(transaction =>
                    transaction.Statement.Account.UserId == _currentUser.UserId &&
                    transaction.TypeOverride == transactionType.Name)
                .ToListAsync(ct);
            foreach (var transaction in transactions)
            {
                transaction.TypeOverride = null;
            }

            var rules = await _db.TransactionCategoryOverrideRules
                .Where(rule =>
                    rule.UserId == _currentUser.UserId &&
                    rule.OverrideCategory == transactionType.Name)
                .ToListAsync(ct);
            _db.TransactionCategoryOverrideRules.RemoveRange(rules);
            _db.TransactionTypes.Remove(transactionType);
            await _db.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<DiscoveryBankTransaction> UpdateTransactionCategoryOverrideAsync(
            int transactionId,
            string categoryOverride,
            bool applyToMatchingTransactions = false,
            bool applyToFutureTransactions = false,
            CancellationToken ct = default)
        {
            var cleanCategory = Clean(categoryOverride)
                ?? throw new InvalidOperationException("Category is required.");
            var transaction = await GetEditableTransactionAsync(transactionId, ct);
            var matchingCategory = await _db.TransactionTypes
                .AsNoTracking()
                .Where(type =>
                    type.Name == cleanCategory &&
                    (type.UserId == _currentUser.UserId ||
                     type.Transactions.Any(transaction => transaction.Statement.Account.UserId == _currentUser.UserId)))
                .Select(type => type.Name)
                .FirstOrDefaultAsync(ct)
                ?? throw new InvalidOperationException("Choose a valid Discovery transaction category.");

            var categoryOverrideValue = string.Equals(
                transaction.Type,
                matchingCategory,
                StringComparison.Ordinal)
                    ? null
                    : matchingCategory;

            if (applyToMatchingTransactions)
            {
                await UpdateMatchingTransactionCategoryOverridesAsync(
                    transaction.Details,
                    transaction.Type,
                    categoryOverrideValue,
                    ct);
            }

            transaction.TypeOverride = categoryOverrideValue;

            if (applyToFutureTransactions)
            {
                await SaveFutureTransactionCategoryOverrideAsync(
                    transaction.Details,
                    transaction.Type,
                    matchingCategory,
                    ct);
            }

            await _db.SaveChangesAsync(ct);
            return _mapper.Map<DiscoveryBankTransaction>(transaction);
        }

        /// <inheritdoc />
        public async Task<DiscoveryBankTransaction> ClearTransactionCategoryOverrideAsync(
            int transactionId,
            bool applyToMatchingTransactions = false,
            CancellationToken ct = default)
        {
            var transaction = await GetEditableTransactionAsync(transactionId, ct);

            if (applyToMatchingTransactions)
            {
                await UpdateMatchingTransactionCategoryOverridesAsync(
                    transaction.Details,
                    transaction.Type,
                    null,
                    ct);
            }

            transaction.TypeOverride = null;
            await _db.SaveChangesAsync(ct);
            return _mapper.Map<DiscoveryBankTransaction>(transaction);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ZInTransactionOverrideHistoryEntry>> GetTransactionOverrideHistoryAsync(
            int transactionId,
            CancellationToken ct = default)
        {
            var history = await _db.TransactionOverrideHistory
                .AsNoTracking()
                .Where(entry =>
                    entry.TransactionId == transactionId &&
                    entry.Transaction.Statement.Account.UserId == _currentUser.UserId)
                .OrderByDescending(entry => entry.ChangedAtUtc)
                .ThenByDescending(entry => entry.Id)
                .ToListAsync(ct);

            return _mapper.Map<IReadOnlyList<ZInTransactionOverrideHistoryEntry>>(history);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ZInTransactionOverrideRule>> GetTransactionOverrideRulesAsync(
            CancellationToken ct = default)
        {
            var rules = await _db.TransactionCategoryOverrideRules
                .AsNoTracking()
                .Where(rule => rule.UserId == _currentUser.UserId)
                .OrderByDescending(rule => rule.CreatedAtUtc)
                .ThenBy(rule => rule.Description)
                .ToListAsync(ct);

            return _mapper.Map<IReadOnlyList<ZInTransactionOverrideRule>>(rules);
        }

        /// <inheritdoc />
        public async Task DeleteTransactionOverrideRuleAsync(int ruleId, CancellationToken ct = default)
        {
            var rule = await _db.TransactionCategoryOverrideRules
                .SingleOrDefaultAsync(
                    item => item.Id == ruleId && item.UserId == _currentUser.UserId,
                    ct);

            if (rule == null)
            {
                return;
            }

            _db.TransactionCategoryOverrideRules.Remove(rule);
            await _db.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ZInTransactionNameRule>> GetTransactionNameRulesAsync(
            CancellationToken ct = default)
        {
            var rules = await _db.TransactionNameRules
                .AsNoTracking()
                .Where(rule => rule.UserId == _currentUser.UserId)
                .OrderByDescending(rule => rule.CreatedAtUtc)
                .ThenBy(rule => rule.Name)
                .ToListAsync(ct);

            return _mapper.Map<IReadOnlyList<ZInTransactionNameRule>>(rules);
        }

        /// <inheritdoc />
        public async Task UpdateTransactionNameRuleAsync(
            int ruleId,
            string name,
            bool applyToFutureTransactions,
            CancellationToken ct = default)
        {
            var cleanName = Clean(name)
                ?? throw new InvalidOperationException("Transaction name is required.");
            var rule = await _db.TransactionNameRules
                .SingleOrDefaultAsync(
                    item => item.Id == ruleId && item.UserId == _currentUser.UserId,
                    ct);

            if (rule == null)
            {
                return;
            }

            rule.Name = cleanName;
            rule.ApplyToFutureTransactions = applyToFutureTransactions;
            if (rule.TransactionId.HasValue)
            {
                var transactionId = rule.TransactionId.Value;
                var transaction = await _db.Transactions
                    .Include(item => item.Statement)
                    .ThenInclude(statement => statement.Account)
                    .SingleOrDefaultAsync(
                        item => item.Id == transactionId &&
                            item.Statement.Account.UserId == _currentUser.UserId,
                        ct);
                if (transaction != null)
                {
                    transaction.NameOverride = cleanName;
                }

                if (applyToFutureTransactions)
                {
                    rule.TransactionId = null;
                }
            }
            else
            {
                await UpdateMatchingTransactionNamesAsync(rule.Description, cleanName, ct);
            }

            await _db.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task DeleteTransactionNameRuleAsync(int ruleId, CancellationToken ct = default)
        {
            var rule = await _db.TransactionNameRules
                .SingleOrDefaultAsync(
                    item => item.Id == ruleId && item.UserId == _currentUser.UserId,
                    ct);

            if (rule == null)
            {
                return;
            }

            if (rule.TransactionId.HasValue)
            {
                var transaction = await _db.Transactions
                    .Include(item => item.Statement)
                    .ThenInclude(statement => statement.Account)
                    .SingleOrDefaultAsync(
                        item => item.Id == rule.TransactionId.Value &&
                            item.Statement.Account.UserId == _currentUser.UserId,
                        ct);
                if (transaction != null)
                {
                    transaction.NameOverride = null;
                }
            }
            else
            {
                await ClearMatchingTransactionNamesAsync(rule.Description, rule.Name, ct);
            }

            _db.TransactionNameRules.Remove(rule);
            await _db.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<TransactionSummary>> GetTransactionSummariesAsync(
            DiscoveryBankTransactionFilter filter,
            CancellationToken ct = default)
        {
            _logger.LogDebug("Getting Discovery Bank transaction summaries.");

            filter ??= new DiscoveryBankTransactionFilter();

            var accountType = Clean(filter.AccountType);
            if (accountType != null &&
                !TryParseAccountType(accountType, out _))
            {
                return Array.Empty<TransactionSummary>();
            }

            var transactions = await BuildQuery(filter)
                .Include(transaction => transaction.Statement)
                .ThenInclude(statement => statement.Account)
                .ToListAsync(ct);

            var summaryTransactions = ApplyMonetaryFilters(transactions, filter)
                .Select(transaction => new DiscoverySummaryTransaction(
                    transaction.Statement.Account.AccountNumber,
                    transaction.Date,
                    transaction.TypeOverride ?? transaction.Type,
                    transaction.Details,
                    transaction.Amount,
                    transaction.IsCredit,
                    transaction.TypeOverride ?? transaction.Type))
                .ToList();

            var matchedIndexes = DiscoveryInternalTransferMatcher.FindMatchedIndexes(
                summaryTransactions
                    .Select((transaction, index) => new DiscoveryInternalTransferCandidate(
                        index,
                        transaction.AccountNumber,
                        transaction.Date,
                        transaction.Description,
                        transaction.Amount,
                        transaction.IsCredit,
                        transaction.Category))
                    .ToList());
            var aggregateTransactions = summaryTransactions
                .Where((_, index) => !matchedIndexes.Contains(index))
                .ToList();

            var moneyIn = BuildSummary(
                aggregateTransactions,
                "Money in",
                isCredit: true);

            var moneyOut = BuildSummary(
                aggregateTransactions,
                "Money out",
                isCredit: false);

            var summaries = new List<TransactionSummary>();
            AddIfNotEmpty(summaries, moneyIn);
            AddIfNotEmpty(summaries, moneyOut);

            if (summaries.Count > 0)
            {
                summaries.Add(new TransactionSummary(
                    "Net movement",
                    moneyIn.Total - moneyOut.Total,
                    new[]
                    {
                        new TransactionSummaryItem("Money in", moneyIn.Total),
                        new TransactionSummaryItem("Money out", moneyOut.Total)
                    }));
            }

            return summaries;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<string>> GetTransactionCategoriesAsync(CancellationToken ct = default, bool includeOverrides = false)
        {
            var userId = _currentUser.UserId;

            var userCategories = await _db.TransactionTypes
                .AsNoTracking()
                .Where(type => type.UserId == userId)
                .Select(type => type.Name)
                .ToListAsync(ct);
            var transactionCategories = await _db.Transactions
                .AsNoTracking()
                .Where(transaction =>
                    transaction.Statement.Account.UserId == userId &&
                    transaction.Type != string.Empty)
                .Select(transaction => transaction.Type)
                .Distinct()
                .ToListAsync(ct);

            if (includeOverrides)
            {
                var overrides = await _db.Transactions
                    .AsNoTracking()
                    .Where(transaction => transaction.Statement.Account.UserId == userId
                        && transaction.TypeOverride != null
                        && !transaction.SplitTransactions.Any())
                    .Select(transaction => transaction.TypeOverride!)
                    .Distinct()
                    .ToListAsync(ct);
                transactionCategories.AddRange(overrides);
            }

            return userCategories
                .Concat(transactionCategories)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(type => type)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<string>> GetTransactionDescriptionsAsync(CancellationToken ct = default)
        {
            var userId = _currentUser.UserId;

            return await _db.Transactions
                .AsNoTracking()
                .Where(transaction => transaction.Statement.Account.UserId == userId)
                .Select(transaction => transaction.DetailsOverride ?? transaction.Details)
                .Distinct()
                .OrderBy(details => details)
                .ToListAsync(ct);
        }

        /// <inheritdoc />
        public async Task DeleteUserDataAsync(string userId, CancellationToken ct = default)
        {
            _logger.LogInformation("Deleting Discovery Bank data for {UserId}.", userId);

            if (Transaction.Current != null)
            {
                await DeleteUserDataCoreAsync(userId, ct);
                return;
            }

            await using var transaction = await _db.Database.BeginTransactionAsync(ct);
            try
            {
                await DeleteUserDataCoreAsync(userId, ct);
                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        }

        private async Task DeleteUserDataCoreAsync(string userId, CancellationToken ct)
        {
            var accountIds = await _db.Accounts
                .Where(account => account.UserId == userId)
                .Select(account => account.Id)
                .ToListAsync(ct);

            if (accountIds.Count == 0)
            {
                await _db.TransactionTypes
                    .Where(type => type.UserId == userId)
                    .ExecuteDeleteAsync(ct);
                await _db.TransactionNameRules
                    .Where(rule => rule.UserId == userId)
                    .ExecuteDeleteAsync(ct);
                return;
            }

            var statementIds = await _db.Statements
                .Where(statement => accountIds.Contains(statement.AccountId))
                .Select(statement => statement.Id)
                .ToListAsync(ct);

            if (statementIds.Count > 0)
            {
                await _db.Transactions
                    .Where(transaction => statementIds.Contains(transaction.StatementId))
                    .ExecuteDeleteAsync(ct);

                var statements = await _db.Statements
                    .Where(statement => statementIds.Contains(statement.Id))
                    .ToListAsync(ct);

                _db.Statements.RemoveRange(statements);
                await _db.SaveChangesAsync(ct);
            }

            await _db.Accounts
                .Where(account => accountIds.Contains(account.Id))
                .ExecuteDeleteAsync(ct);

            await _db.TransactionTypes
                .Where(type => type.UserId == userId)
                .ExecuteDeleteAsync(ct);

            await _db.TransactionNameRules
                .Where(rule => rule.UserId == userId)
                .ExecuteDeleteAsync(ct);
        }

        private IQueryable<DiscoveryTransactionEntity> BuildQuery(DiscoveryBankTransactionFilter filter)
        {
            var userId = _currentUser.UserId;
            var query = _db.Transactions
                .AsNoTracking()
                .Where(transaction => transaction.Statement.Account.UserId == userId);

            if (!filter.IncludeSplitParents)
                query = query.Where(transaction => !transaction.SplitTransactions.Any());

            var accountType = Clean(filter.AccountType);
            if (accountType != null &&
                TryParseAccountType(accountType, out var parsedAccountType))
            {
                query = query.Where(transaction => transaction.Statement.Account.AccountType == parsedAccountType);
            }

            var accountNumber = Clean(filter.AccountNumber);
            var accountNumbers = Clean(filter.AccountNumbers);
            if (accountNumbers.Count > 0)
            {
                query = query.Where(transaction => accountNumbers.Contains(transaction.Statement.Account.AccountNumber));
            }
            else if (accountNumber != null)
            {
                query = query.Where(transaction => transaction.Statement.Account.AccountNumber == accountNumber);
            }

            if (filter.FromDate.HasValue)
            {
                var fromDate = AsUtcDate(filter.FromDate.Value);
                query = query.Where(transaction => transaction.Date >= fromDate);
            }

            if (filter.ToDate.HasValue)
            {
                var toDateExclusive = AsUtcDate(filter.ToDate.Value).AddDays(1);
                query = query.Where(transaction => transaction.Date < toDateExclusive);
            }

            var type = Clean(filter.Type);
            if (type != null)
            {
                query = query.Where(transaction => (transaction.TypeOverride ?? transaction.Type) == type);
            }

            var cardNumberMasked = Clean(filter.CardNumberMasked);
            if (cardNumberMasked != null)
            {
                query = query.Where(transaction => transaction.CardNumberMasked == cardNumberMasked);
            }

            var details = Clean(filter.Details);
            if (details != null)
            {
                var detailsSearch = details.ToLower();
                query = query.Where(transaction =>
                    (transaction.DetailsOverride ?? transaction.Details).ToLower().Contains(detailsSearch));
            }

            if (filter.IsCredit.HasValue)
            {
                query = query.Where(transaction => transaction.IsCredit == filter.IsCredit.Value);
            }

            return query;
        }

        private static IEnumerable<DiscoveryTransactionEntity> ApplyMonetaryFilters(
            IEnumerable<DiscoveryTransactionEntity> transactions,
            DiscoveryBankTransactionFilter filter)
        {
            return transactions
                .Where(transaction => !filter.MinimumAmount.HasValue || transaction.Amount >= filter.MinimumAmount.Value)
                .Where(transaction => !filter.MaximumAmount.HasValue || transaction.Amount <= filter.MaximumAmount.Value);
        }

        private static IOrderedEnumerable<DiscoveryTransactionEntity> ApplySort(
            IEnumerable<DiscoveryTransactionEntity> query,
            DiscoveryBankTransactionSort sort)
        {
            var ordered = sort.SortBy switch
            {
                DiscoveryBankTransactionSortBy.Type => Sort(query, sort.Direction, transaction => transaction.TypeOverride ?? transaction.Type),
                DiscoveryBankTransactionSortBy.CardNumberMasked => Sort(query, sort.Direction, transaction => transaction.CardNumberMasked),
                DiscoveryBankTransactionSortBy.Details => Sort(query, sort.Direction, transaction => transaction.DetailsOverride ?? transaction.Details),
                DiscoveryBankTransactionSortBy.Amount => Sort(query, sort.Direction, transaction => transaction.Amount),
                DiscoveryBankTransactionSortBy.IsCredit => Sort(query, sort.Direction, transaction => transaction.IsCredit),
                _ => Sort(query, sort.Direction, transaction => transaction.Date)
            };

            return ordered.ThenBy(transaction => transaction.Id);
        }

        private static IOrderedEnumerable<DiscoveryTransactionEntity> Sort<TKey>(
            IEnumerable<DiscoveryTransactionEntity> query,
            TransactionSortDirection direction,
            Func<DiscoveryTransactionEntity, TKey> keySelector)
        {
            return direction == TransactionSortDirection.Descending
                ? query.OrderByDescending(keySelector)
                : query.OrderBy(keySelector);
        }

        private async Task<DiscoveryTransactionEntity> GetEditableTransactionAsync(
            int transactionId,
            CancellationToken ct)
        {
            return await _db.Transactions
                .Include(transaction => transaction.Statement)
                .ThenInclude(statement => statement.Account)
                .SingleOrDefaultAsync(transaction =>
                    transaction.Id == transactionId &&
                    transaction.Statement.Account.UserId == _currentUser.UserId, ct)
                ?? throw new InvalidOperationException("The selected transaction could not be found.");
        }

        private async Task<IReadOnlyDictionary<string, DiscoveryTransactionType>> ResolveSplitCategoriesAsync(
            IReadOnlyList<ValidatedTransactionSplitChild> children,
            CancellationToken ct)
        {
            var names = children.Select(child => child.Category).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var categories = await _db.TransactionTypes
                .Where(type =>
                    names.Contains(type.Name) &&
                    (type.UserId == _currentUser.UserId ||
                     type.Transactions.Any(transaction => transaction.Statement.Account.UserId == _currentUser.UserId)))
                .ToListAsync(ct);

            var result = categories
                .GroupBy(category => category.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
            if (result.Count != names.Count)
                throw new InvalidOperationException("Choose a valid Discovery transaction category for every split child.");

            return result;
        }

        private async Task UpdateMatchingTransactionCategoryOverridesAsync(
            string description,
            string category,
            string? categoryOverride,
            CancellationToken ct)
        {
            var normalizedDescription = NormalizeMatchText(description);
            var transactions = await _db.Transactions
                .Include(transaction => transaction.Statement)
                .ThenInclude(statement => statement.Account)
                .Where(transaction =>
                    transaction.Statement.Account.UserId == _currentUser.UserId)
                .ToListAsync(ct);

            foreach (var transaction in transactions.Where(transaction =>
                NormalizeMatchText(transaction.Details) == normalizedDescription &&
                string.Equals(transaction.Type, category, StringComparison.OrdinalIgnoreCase)))
            {
                transaction.TypeOverride = categoryOverride;
            }
        }

        private async Task UpdateMatchingTransactionDescriptionOverridesAsync(
            string description,
            string category,
            string? descriptionOverride,
            CancellationToken ct)
        {
            var normalizedDescription = NormalizeMatchText(description);
            var transactions = await _db.Transactions
                .Include(transaction => transaction.Statement)
                .ThenInclude(statement => statement.Account)
                .Where(transaction =>
                    transaction.Statement.Account.UserId == _currentUser.UserId)
                .ToListAsync(ct);

            foreach (var transaction in transactions.Where(transaction =>
                NormalizeMatchText(transaction.Details) == normalizedDescription &&
                string.Equals(transaction.Type, category, StringComparison.OrdinalIgnoreCase)))
            {
                transaction.DetailsOverride = descriptionOverride;
            }
        }

        private async Task UpdateMatchingTransactionNamesAsync(
            string description,
            string name,
            CancellationToken ct)
        {
            var normalizedDescription = NormalizeMatchText(description);
            var transactions = await _db.Transactions
                .Include(transaction => transaction.Statement)
                .ThenInclude(statement => statement.Account)
                .Where(transaction => transaction.Statement.Account.UserId == _currentUser.UserId)
                .ToListAsync(ct);

            foreach (var transaction in transactions.Where(transaction =>
                NormalizeMatchText(transaction.Details) == normalizedDescription))
            {
                transaction.NameOverride = name;
            }
        }

        private async Task ClearMatchingTransactionNamesAsync(
            string description,
            string name,
            CancellationToken ct)
        {
            var normalizedDescription = NormalizeMatchText(description);
            var transactions = await _db.Transactions
                .Include(transaction => transaction.Statement)
                .ThenInclude(statement => statement.Account)
                .Where(transaction => transaction.Statement.Account.UserId == _currentUser.UserId)
                .ToListAsync(ct);

            foreach (var transaction in transactions.Where(transaction =>
                NormalizeMatchText(transaction.Details) == normalizedDescription &&
                string.Equals(transaction.NameOverride, name, StringComparison.Ordinal)))
            {
                transaction.NameOverride = null;
            }
        }

        private async Task SaveTransactionNameRuleAsync(
            int transactionId,
            string description,
            string name,
            bool applyToMatchingTransactions,
            bool applyToFutureTransactions,
            CancellationToken ct)
        {
            var useDescriptionScope = applyToMatchingTransactions || applyToFutureTransactions;
            var normalizedDescription = NormalizeMatchText(description);
            var rules = await _db.TransactionNameRules
                .Where(rule => rule.UserId == _currentUser.UserId)
                .ToListAsync(ct);
            var existingRule = rules.SingleOrDefault(rule => useDescriptionScope
                ? !rule.TransactionId.HasValue && NormalizeMatchText(rule.Description) == normalizedDescription
                : rule.TransactionId == transactionId);

            if (existingRule == null)
            {
                _db.TransactionNameRules.Add(new DiscoveryNameRuleEntity
                {
                    UserId = _currentUser.UserId,
                    TransactionId = useDescriptionScope ? null : transactionId,
                    Description = description,
                    Name = name,
                    ApplyToFutureTransactions = applyToFutureTransactions,
                    CreatedAtUtc = DateTime.UtcNow
                });
                return;
            }

            existingRule.Name = name;
            existingRule.Description = description;
            existingRule.ApplyToFutureTransactions = applyToFutureTransactions;
        }

        private async Task SaveFutureTransactionCategoryOverrideAsync(
            string description,
            string category,
            string overrideCategory,
            CancellationToken ct)
        {
            var normalizedDescription = NormalizeMatchText(description);
            var existingRule = (await _db.TransactionCategoryOverrideRules
                .Where(rule => rule.UserId == _currentUser.UserId)
                .ToListAsync(ct))
                .SingleOrDefault(rule =>
                    NormalizeMatchText(rule.Description) == normalizedDescription &&
                    string.Equals(rule.Category, category, StringComparison.OrdinalIgnoreCase));

            if (string.Equals(category, overrideCategory, StringComparison.Ordinal))
            {
                if (existingRule != null)
                {
                    _db.TransactionCategoryOverrideRules.Remove(existingRule);
                }

                return;
            }

            if (existingRule == null)
            {
                _db.TransactionCategoryOverrideRules.Add(new DiscoveryCategoryOverrideRuleEntity
                {
                    UserId = _currentUser.UserId,
                    Description = description,
                    Category = category,
                    OverrideCategory = overrideCategory,
                    CreatedAtUtc = DateTime.UtcNow
                });
                return;
            }

            existingRule.OverrideCategory = overrideCategory;
        }

        private async Task ApplyFutureTransactionCategoryOverridesAsync(CancellationToken ct)
        {
            var rules = await _db.TransactionCategoryOverrideRules
                .AsNoTracking()
                .Where(rule => rule.UserId == _currentUser.UserId)
                .ToListAsync(ct);

            foreach (var rule in rules)
            {
                await UpdateMatchingTransactionCategoryOverridesAsync(
                    rule.Description,
                    rule.Category,
                    rule.OverrideCategory,
                    ct);
            }

            await _db.SaveChangesAsync(ct);
        }

        private async Task ApplyFutureTransactionNamesAsync(CancellationToken ct)
        {
            var rules = await _db.TransactionNameRules
                .AsNoTracking()
                .Where(rule =>
                    rule.UserId == _currentUser.UserId &&
                    rule.ApplyToFutureTransactions &&
                    !rule.TransactionId.HasValue)
                .ToListAsync(ct);

            foreach (var rule in rules)
            {
                await UpdateMatchingTransactionNamesAsync(rule.Description, rule.Name, ct);
            }

            await _db.SaveChangesAsync(ct);
        }

        private static string NormalizeMatchText(string value)
        {
            return string.Concat(value.Where(character => !char.IsWhiteSpace(character)))
                .ToUpperInvariant();
        }

        private static TransactionSummary BuildSummary(
            IReadOnlyList<DiscoverySummaryTransaction> transactions,
            string name,
            bool isCredit)
        {
            var items = transactions
                .Where(transaction => transaction.IsCredit == isCredit)
                .GroupBy(transaction => transaction.Type)
                .Select(group => new TransactionSummaryItem(
                    group.Key,
                    group.Sum(transaction => transaction.Amount)))
                .OrderByDescending(item => item.Amount)
                .ToList();

            return new TransactionSummary(name, items.Sum(item => item.Amount), items);
        }

        private static void AddIfNotEmpty(List<TransactionSummary> summaries, TransactionSummary summary)
        {
            if (summary.Items.Count > 0)
            {
                summaries.Add(summary);
            }
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private async Task<DiscoveryTransactionType> GetCustomTransactionCategoryAsync(
            int categoryId,
            CancellationToken ct)
        {
            return await _db.TransactionTypes
                .Where(type =>
                    type.Id == categoryId &&
                    type.UserId == _currentUser.UserId &&
                    !type.Transactions.Any(transaction => transaction.ParentTransactionId == null))
                .FirstOrDefaultAsync(ct)
                ?? throw new InvalidOperationException("Custom Discovery category not found.");
        }

        private static IReadOnlyList<string> Clean(IReadOnlyCollection<string>? values)
        {
            return values?
                .Select(Clean)
                .Where(value => value != null)
                .Select(value => value!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList() ?? [];
        }

        private static DateTime AsUtcDate(DateTime value)
        {
            return DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);
        }

        private static IReadOnlyList<BankCreditUtilizationPoint> BuildDiscoveryTransactionUtilizationPoints(
            IEnumerable<DiscoveryCreditCardStatement> statements,
            decimal creditLimit)
        {
            var orderedStatements = statements
                .OrderBy(statement => statement.PeriodTo)
                .ThenBy(statement => statement.Id)
                .ToList();
            var openingStatement = orderedStatements.FirstOrDefault();
            if (openingStatement == null)
            {
                return [];
            }

            var checkpointByMonth = orderedStatements
                .GroupBy(statement => new DateTime(statement.PeriodTo.Year, statement.PeriodTo.Month, 1))
                .ToDictionary(
                    group => group.Key,
                    group => group.OrderByDescending(statement => statement.PeriodTo).ThenByDescending(statement => statement.Id).First());
            var transactions = orderedStatements
                .SelectMany(statement => statement.Transactions)
                .Where(transaction => !transaction.ParentTransactionId.HasValue)
                .OrderBy(transaction => transaction.Date)
                .ThenBy(transaction => transaction.Id)
                .ToList();

            var firstMonth = new[]
            {
                new DateTime(openingStatement.PeriodFrom.Year, openingStatement.PeriodFrom.Month, 1),
                transactions.Count == 0
                    ? new DateTime(openingStatement.PeriodTo.Year, openingStatement.PeriodTo.Month, 1)
                    : new DateTime(transactions.Min(transaction => transaction.Date).Year, transactions.Min(transaction => transaction.Date).Month, 1)
            }.Min();
            var lastMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var latestDataMonth = new[]
            {
                new DateTime(orderedStatements.Max(statement => statement.PeriodTo).Year, orderedStatements.Max(statement => statement.PeriodTo).Month, 1),
                transactions.Count == 0
                    ? new DateTime(openingStatement.PeriodTo.Year, openingStatement.PeriodTo.Month, 1)
                    : new DateTime(transactions.Max(transaction => transaction.Date).Year, transactions.Max(transaction => transaction.Date).Month, 1)
            }.Max();
            if (latestDataMonth > lastMonth)
            {
                lastMonth = latestDataMonth;
            }

            var points = new List<BankCreditUtilizationPoint>();
            var utilized = Math.Max(-openingStatement.OpeningBalance, 0m);
            for (var month = firstMonth; month <= lastMonth; month = month.AddMonths(1))
            {
                var monthEndExclusive = month.AddMonths(1);
                var transactionStartExclusive = month == firstMonth
                    ? openingStatement.PeriodFrom.Date
                    : month.AddDays(-1);
                if (checkpointByMonth.TryGetValue(month, out var checkpointStatement))
                {
                    utilized = Math.Max(-checkpointStatement.ClosingBalance, 0m);
                    transactionStartExclusive = checkpointStatement.PeriodTo.Date;
                }

                utilized += transactions
                    .Where(transaction => transaction.Date.Date > transactionStartExclusive &&
                        transaction.Date.Date < monthEndExclusive)
                    .Sum(transaction => transaction.IsCredit ? -transaction.Amount : transaction.Amount);
                utilized = Math.Max(utilized, 0m);

                points.Add(new BankCreditUtilizationPoint(month, utilized, creditLimit));
            }

            return points;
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

        private sealed record DiscoverySummaryTransaction(
            string AccountNumber,
            DateTime Date,
            string Type,
            string Description,
            decimal Amount,
            bool IsCredit,
            string Category);
    }
}
