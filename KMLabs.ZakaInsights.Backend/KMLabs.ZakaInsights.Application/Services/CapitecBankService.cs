using System.Transactions;
using AutoMapper;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Statements;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using CapitecClassificationEntity = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.Classification;
using CapitecCategoryOverrideRuleEntity = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.TransactionCategoryOverrideRule;
using CapitecNameRuleEntity = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.TransactionNameRule;
using CapitecTransactionEntity = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.Transaction;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public class CapitecBankService : ICapitecBankService
    {
        /// <inheritdoc />
        public Task<T> InWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct) =>
            KMLabs.ZakaInsights.Application.Services.ApplicationWriteTransaction.RunAsync(_db, write, isApplied, ct);

        private readonly IStatementImportService _statementImportService;
        private readonly CapitecBankDbContext _db;
        private readonly ILogger<CapitecBankService> _logger;
        private readonly ICurrentUserContext _currentUser;
        private readonly IMapper _mapper;

        /// <summary>
        /// Creates a new Capitec Bank service.
        /// </summary>
        /// <param name="statementImportService">The statement import service.</param>
        /// <param name="db">The Capitec Bank data context.</param>
        /// <param name="logger">The logger used for Capitec Bank diagnostics.</param>
        /// <param name="currentUser">The signed-in user context.</param>
        /// <param name="mapper">The object mapper.</param>
        public CapitecBankService(
            IStatementImportService statementImportService,
            CapitecBankDbContext db,
            ILogger<CapitecBankService> logger,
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
            _logger.LogDebug("Importing Capitec PDF statement.");

            await _statementImportService.ImportAsync(
                StatementProvider.Capitec,
                CapitecStatementImportType.Pdf,
                stream,
                _currentUser.UserId,
                options: null,
                ct);

            await ApplyFutureTransactionCategoryOverridesAsync(ct);
            await ApplyFutureTransactionNamesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<StatementImportBatchResult> ImportStatementsAsync(
            IReadOnlyCollection<StatementImportFile> files,
            CancellationToken ct = default)
        {
            _logger.LogDebug("Importing {Count} Capitec PDF statements.", files.Count);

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
            _logger.LogDebug("Getting Capitec accounts.");

            var accounts = await _db.Accounts
                .AsNoTracking()
                .Include(account => account.AccountType)
                .Include(account => account.Statements)
                .Where(account => account.UserId == _currentUser.UserId)
                .OrderBy(account => account.AccountType.Name)
                .ThenBy(account => account.AccountNumber)
                .ToListAsync(ct);

            return accounts.Select(account =>
            {
                var statement = account.Statements
                    .OrderByDescending(item => item.ToDate)
                    .ThenByDescending(item => item.Id)
                    .FirstOrDefault();

                return new BankAccountInfo(
                    account.AccountNumber,
                    account.AccountType.Name,
                    account.Name,
                    statement?.ClosingBalance,
                    statement?.OpeningBalance,
                    statement?.AvailableBalance,
                    statement?.FromDate,
                    statement?.ToDate,
                    CreditLimit: account.AccountType.Name.Contains("credit", StringComparison.OrdinalIgnoreCase) && statement != null
                        ? Math.Max(statement.AvailableBalance + Math.Abs(statement.ClosingBalance), 0m)
                        : null,
                    StatementMonths: account.Statements
                        .Select(item => new DateTime(item.ToDate.Year, item.ToDate.Month, 1))
                        .Distinct()
                        .OrderByDescending(item => item)
                        .ToList(),
                    StatementHistory: account.Statements
                        .GroupBy(item => new DateTime(item.ToDate.Year, item.ToDate.Month, 1))
                        .Select(group =>
                        {
                            var latest = group.OrderByDescending(item => item.CreatedAtUtc).ThenByDescending(item => item.Id).First();
                            return new StatementHistoryItem(group.Key, latest.CreatedAtUtc, latest.DocumentId);
                        })
                        .OrderByDescending(item => item.Month)
                        .ToList())
                {
                    StatementCoverage = account.Statements
                        .Select(item => new StatementCoverageRange(item.FromDate, item.ToDate, item.ClosingBalance,
                            account.AccountType.Name.Contains("credit", StringComparison.OrdinalIgnoreCase) ? item.AvailableBalance : null))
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
                .Include(item => item.AccountType)
                .SingleOrDefaultAsync(item =>
                    item.UserId == _currentUser.UserId &&
                    item.AccountNumber == cleanAccountNumber, ct)
                ?? throw new InvalidOperationException("The selected account could not be found.");

            account.Name = cleanName;
            await _db.SaveChangesAsync(ct);

            return new BankAccountInfo(
                account.AccountNumber,
                account.AccountType.Name,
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
                var summaryIds = await _db.StatementIssuedSummaries.Where(item => statementIds.Contains(item.StatementId)).Select(item => item.Id).ToListAsync(ct);
                if (summaryIds.Count > 0)
                    await _db.StatementIssuedSummaryItems.Where(item => summaryIds.Contains(item.StatementIssuedSummaryId)).ExecuteDeleteAsync(ct);
                await _db.StatementIssuedSummaries.Where(item => statementIds.Contains(item.StatementId)).ExecuteDeleteAsync(ct);
                await _db.Transactions.Where(item => statementIds.Contains(item.StatementId)).ExecuteDeleteAsync(ct);
                await _db.Statements.Where(item => statementIds.Contains(item.Id)).ExecuteDeleteAsync(ct);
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
                    item.ToDate >= monthStart &&
                    item.ToDate < monthEnd)
                .Select(item => item.Id)
                .ToListAsync(ct);

            if (statementIds.Count == 0)
                throw new InvalidOperationException("The selected statement could not be found.");

            await using var transaction = await _db.Database.BeginTransactionAsync(ct);
            try
            {
                var summaryIds = await _db.StatementIssuedSummaries
                    .Where(item => statementIds.Contains(item.StatementId))
                    .Select(item => item.Id)
                    .ToListAsync(ct);

                if (summaryIds.Count > 0)
                {
                    await _db.StatementIssuedSummaryItems
                        .Where(item => summaryIds.Contains(item.StatementIssuedSummaryId))
                        .ExecuteDeleteAsync(ct);
                }

                await _db.StatementIssuedSummaries
                    .Where(item => statementIds.Contains(item.StatementId))
                    .ExecuteDeleteAsync(ct);
                await _db.Transactions
                    .Where(item => statementIds.Contains(item.StatementId))
                    .ExecuteDeleteAsync(ct);
                await _db.Statements
                    .Where(item => statementIds.Contains(item.Id))
                    .ExecuteDeleteAsync(ct);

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
                .Include(item => item.AccountType)
                .Include(item => item.Statements)
                .ThenInclude(statement => statement.Transactions)
                .SingleOrDefaultAsync(item =>
                    item.UserId == _currentUser.UserId && item.AccountNumber == cleanAccountNumber, ct)
                ?? throw new InvalidOperationException("The selected account could not be found.");
            if (!account.AccountType.Name.Contains("credit", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Credit utilization is only available for credit accounts.");

            var latestStatement = account.Statements.OrderByDescending(item => item.ToDate).ThenByDescending(item => item.Id).FirstOrDefault()
                ?? throw new InvalidOperationException("A credit statement is required to calculate utilization.");
            var creditLimit = GetCapitecCreditLimit(latestStatement);
            var points = BuildCapitecTransactionUtilizationPoints(account.Statements, creditLimit);

            return new BankCreditUtilizationInfo(creditLimit, account.UtilizationTargetPercent, points);
        }

        /// <inheritdoc />
        public async Task SetCreditUtilizationTargetAsync(
            string accountNumber,
            decimal targetPercent,
            CancellationToken ct = default)
        {
            if (targetPercent <= 0m || targetPercent > 100m)
                throw new InvalidOperationException("The utilization target must be greater than 0% and no more than 100%.");
            var cleanAccountNumber = Clean(accountNumber) ?? throw new InvalidOperationException("Account number is required.");
            var account = await _db.Accounts
                .Include(item => item.AccountType)
                .SingleOrDefaultAsync(item => item.UserId == _currentUser.UserId && item.AccountNumber == cleanAccountNumber, ct)
                ?? throw new InvalidOperationException("The selected account could not be found.");
            if (!account.AccountType.Name.Contains("credit", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Utilization targets can only be set for credit accounts.");
            account.UtilizationTargetPercent = targetPercent;
            await _db.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<CapitecBankTransaction>> GetTransactionsAsync(
            CapitecBankTransactionFilter filter,
            CancellationToken ct = default)
        {
            _logger.LogDebug("Getting Capitec transactions.");

            filter ??= new CapitecBankTransactionFilter();

            var query = BuildQuery(filter);
            var transactions = await query
                .Include(transaction => transaction.Statement)
                .ThenInclude(statement => statement.Account)
                .Include(transaction => transaction.Classification)
                .Include(transaction => transaction.SplitTransactions)
                .ToListAsync(ct);

            return ApplySort(
                    ApplyMonetaryFilters(RemoveDuplicateTransactions(transactions), filter),
                    filter.Sort ?? new CapitecBankTransactionSort())
                .Select(_mapper.Map<CapitecBankTransaction>)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<CapitecBankTransaction>> GetTransactionSplitAsync(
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
                .Include(transaction => transaction.Classification)
                .Include(transaction => transaction.SplitTransactions.Where(child => child.Statement.Account.UserId == userId))
                .OrderBy(transaction => transaction.ParentTransactionId.HasValue)
                .ThenBy(transaction => transaction.Id)
                .ToListAsync(ct);

            return records.Select(_mapper.Map<CapitecBankTransaction>).ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<CapitecBankTransaction>> SaveTransactionSplitAsync(
            int transactionId,
            IReadOnlyList<SaveZInTransactionSplitChildRequest> children,
            CancellationToken ct = default,
            bool expectUnsplit = false)
        {
            var parent = await _db.Transactions
                .Include(transaction => transaction.Statement)
                    .ThenInclude(statement => statement.Account)
                .Include(transaction => transaction.Classification)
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

            var parentAmount = Math.Abs(parent.MoneyIn ?? parent.MoneyOut ?? parent.Fee ?? 0m);
            var validatedChildren = TransactionSplitValidator.Validate(parentAmount, children);
            var categories = await ResolveSplitCategoriesAsync(validatedChildren, ct);

            if (parent.SplitTransactions.Count > 0)
                _db.Transactions.RemoveRange(parent.SplitTransactions);

            var hasTransactionAmount = parent.MoneyIn.HasValue || parent.MoneyOut.HasValue;
            var created = validatedChildren.Select((child, index) =>
            {
                var directedAmount = TransactionSplitValidator.PreserveCapitecDirection(
                    parent.MoneyIn,
                    parent.MoneyOut,
                    child.Amount);
                return new CapitecTransactionEntity
                {
                    StatementId = parent.StatementId,
                    ParentTransactionId = parent.Id,
                    Date = parent.Date,
                    Description = child.Description,
                    ClassificationId = categories[child.Category].Id,
                    MoneyIn = directedAmount.MoneyIn,
                    MoneyOut = directedAmount.MoneyOut,
                    Fee = hasTransactionAmount && index == 0 ? parent.Fee : null,
                    Balance = parent.Balance
                };
            }).ToList();

            _db.Transactions.AddRange(created);
            await _db.SaveChangesAsync(ct);

            foreach (var child in created)
            {
                child.Statement = parent.Statement;
                child.Classification = categories[validatedChildren[created.IndexOf(child)].Category];
            }

            return created.Select(_mapper.Map<CapitecBankTransaction>).ToList();
        }

        /// <inheritdoc />
        public async Task<CapitecBankTransaction> UpdateSplitTransactionAsync(
            int transactionId,
            UpdateZInSplitTransactionRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var child = await _db.Transactions
                .Include(transaction => transaction.Statement)
                    .ThenInclude(statement => statement.Account)
                .Include(transaction => transaction.Classification)
                .Include(transaction => transaction.ParentTransaction!)
                    .ThenInclude(parent => parent.SplitTransactions)
                        .ThenInclude(splitTransaction => splitTransaction.Classification)
                .SingleOrDefaultAsync(transaction =>
                    transaction.Id == transactionId &&
                    transaction.Statement.Account.UserId == _currentUser.UserId, ct)
                ?? throw new InvalidOperationException("The selected transaction could not be found.");

            if (child.ParentTransaction == null)
                throw new InvalidOperationException("Only a split child transaction can be edited with this operation.");

            var validated = TransactionSplitValidator.Validate(
                Math.Abs(child.ParentTransaction.MoneyIn ?? child.ParentTransaction.MoneyOut ?? child.ParentTransaction.Fee ?? 0m),
                child.ParentTransaction.SplitTransactions
                    .OrderBy(transaction => transaction.Id)
                    .Select(transaction => transaction.Id == child.Id
                        ? new SaveZInTransactionSplitChildRequest(request.Description, request.Amount, request.Category)
                        : new SaveZInTransactionSplitChildRequest(
                            transaction.DescriptionOverride ?? transaction.Description,
                            Math.Abs(transaction.MoneyIn ?? transaction.MoneyOut ?? 0m),
                            transaction.CategoryOverride ?? transaction.Classification.Name))
                    .ToList());
            var updatedValues = validated[child.ParentTransaction.SplitTransactions
                .OrderBy(transaction => transaction.Id)
                .Select(transaction => transaction.Id)
                .ToList()
                .IndexOf(child.Id)];
            var categories = await ResolveSplitCategoriesAsync([updatedValues], ct);

            child.Description = updatedValues.Description;
            child.DescriptionOverride = null;
            child.ClassificationId = categories[updatedValues.Category].Id;
            child.Classification = categories[updatedValues.Category];
            child.CategoryOverride = null;
            if (child.MoneyIn.HasValue)
                child.MoneyIn = updatedValues.Amount;
            else
                child.MoneyOut = -updatedValues.Amount;

            await _db.SaveChangesAsync(ct);
            return _mapper.Map<CapitecBankTransaction>(child);
        }

        /// <inheritdoc />
        public async Task<CapitecBankTransaction> RevertTransactionSplitAsync(
            int transactionId,
            CancellationToken ct = default)
        {
            var parent = await _db.Transactions
                .Include(transaction => transaction.Statement)
                    .ThenInclude(statement => statement.Account)
                .Include(transaction => transaction.Classification)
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
            return _mapper.Map<CapitecBankTransaction>(parent);
        }

        /// <inheritdoc />
        public async Task<CapitecBankTransaction> UpdateTransactionDescriptionOverrideAsync(
            int transactionId,
            string descriptionOverride,
            bool applyToMatchingTransactions = false,
            CancellationToken ct = default)
        {
            var cleanDescription = Clean(descriptionOverride)
                ?? throw new InvalidOperationException("Description is required.");
            var transaction = await GetEditableTransactionAsync(transactionId, ct);

            var descriptionOverrideValue = string.Equals(
                transaction.Description,
                cleanDescription,
                StringComparison.Ordinal)
                    ? null
                    : cleanDescription;

            if (applyToMatchingTransactions)
            {
                await UpdateMatchingTransactionDescriptionOverridesAsync(
                    transaction.Description,
                    transaction.Classification.Name,
                    descriptionOverrideValue,
                    ct);
            }

            transaction.DescriptionOverride = descriptionOverrideValue;
            await _db.SaveChangesAsync(ct);
            return _mapper.Map<CapitecBankTransaction>(transaction);
        }

        /// <inheritdoc />
        public async Task<CapitecBankTransaction> ClearTransactionDescriptionOverrideAsync(
            int transactionId,
            bool applyToMatchingTransactions = false,
            CancellationToken ct = default)
        {
            var transaction = await GetEditableTransactionAsync(transactionId, ct);

            if (applyToMatchingTransactions)
            {
                await UpdateMatchingTransactionDescriptionOverridesAsync(
                    transaction.Description,
                    transaction.Classification.Name,
                    null,
                    ct);
            }

            transaction.DescriptionOverride = null;
            await _db.SaveChangesAsync(ct);
            return _mapper.Map<CapitecBankTransaction>(transaction);
        }

        /// <inheritdoc />
        public async Task<CapitecBankTransaction> UpdateTransactionNameAsync(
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
                await UpdateMatchingTransactionNamesAsync(transaction.Description, cleanName, ct);
            }

            transaction.NameOverride = cleanName;
            await SaveTransactionNameRuleAsync(
                transaction.Id,
                transaction.Description,
                cleanName,
                applyToMatchingTransactions,
                applyToFutureTransactions,
                ct);

            await _db.SaveChangesAsync(ct);
            return _mapper.Map<CapitecBankTransaction>(transaction);
        }

        /// <inheritdoc />
        public async Task<string> CreateTransactionCategoryAsync(
            string category,
            CancellationToken ct = default)
        {
            var cleanCategory = Clean(category)
                ?? throw new InvalidOperationException("Category is required.");
            var matchingCategory = await _db.Classifications
                .Where(classification =>
                    classification.UserId == _currentUser.UserId &&
                    classification.Name == cleanCategory)
                .FirstOrDefaultAsync(ct);

            if (matchingCategory != null)
            {
                return matchingCategory.Name;
            }

            matchingCategory = new CapitecClassificationEntity
            {
                Name = cleanCategory,
                UserId = _currentUser.UserId
            };
            _db.Classifications.Add(matchingCategory);
            await _db.SaveChangesAsync(ct);

            return matchingCategory.Name;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ZInProviderCategory>> GetCustomTransactionCategoriesAsync(
            CancellationToken ct = default)
        {
            return await _db.Classifications
                .AsNoTracking()
                .Where(classification =>
                    classification.UserId == _currentUser.UserId &&
                    !classification.Transactions.Any(transaction => transaction.ParentTransactionId == null))
                .OrderBy(classification => classification.Name)
                .Select(classification => new ZInProviderCategory(classification.Id, classification.Name))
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
            var classification = await GetCustomTransactionCategoryAsync(categoryId, ct);
            var originalName = classification.Name;

            var duplicateExists = await _db.Classifications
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
                        transaction.CategoryOverride == originalName)
                    .ToListAsync(ct);
                foreach (var transaction in transactions)
                {
                    transaction.CategoryOverride = cleanCategory;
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

                classification.Name = cleanCategory;
                await _db.SaveChangesAsync(ct);
            }

            return new ZInProviderCategory(classification.Id, classification.Name);
        }

        /// <inheritdoc />
        public async Task DeleteCustomTransactionCategoryAsync(
            int categoryId,
            CancellationToken ct = default)
        {
            var classification = await GetCustomTransactionCategoryAsync(categoryId, ct);
            var isUsedBySplit = await _db.Transactions.AnyAsync(
                transaction =>
                    transaction.ClassificationId == categoryId &&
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
                    transaction.CategoryOverride == classification.Name)
                .ToListAsync(ct);
            foreach (var transaction in transactions)
            {
                transaction.CategoryOverride = null;
            }

            var rules = await _db.TransactionCategoryOverrideRules
                .Where(rule =>
                    rule.UserId == _currentUser.UserId &&
                    rule.OverrideCategory == classification.Name)
                .ToListAsync(ct);
            _db.TransactionCategoryOverrideRules.RemoveRange(rules);
            _db.Classifications.Remove(classification);
            await _db.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<CapitecBankTransaction> UpdateTransactionCategoryOverrideAsync(
            int transactionId,
            string categoryOverride,
            bool applyToMatchingTransactions = false,
            bool applyToFutureTransactions = false,
            CancellationToken ct = default)
        {
            var cleanCategory = Clean(categoryOverride)
                ?? throw new InvalidOperationException("Category is required.");
            var transaction = await GetEditableTransactionAsync(transactionId, ct);
            var matchingCategory = await _db.Classifications
                .AsNoTracking()
                .Where(classification =>
                    classification.Name == cleanCategory &&
                    (classification.UserId == _currentUser.UserId ||
                     classification.Transactions.Any(transaction => transaction.Statement.Account.UserId == _currentUser.UserId)))
                .Select(classification => classification.Name)
                .FirstOrDefaultAsync(ct)
                ?? throw new InvalidOperationException("Choose a valid Capitec transaction category.");

            var categoryOverrideValue = string.Equals(
                transaction.Classification.Name,
                matchingCategory,
                StringComparison.Ordinal)
                    ? null
                    : matchingCategory;

            if (applyToMatchingTransactions)
            {
                await UpdateMatchingTransactionCategoryOverridesAsync(
                    transaction.Description,
                    transaction.Classification.Name,
                    categoryOverrideValue,
                    ct);
            }

            transaction.CategoryOverride = categoryOverrideValue;

            if (applyToFutureTransactions)
            {
                await SaveFutureTransactionCategoryOverrideAsync(
                    transaction.Description,
                    transaction.Classification.Name,
                    matchingCategory,
                    ct);
            }

            await _db.SaveChangesAsync(ct);
            return _mapper.Map<CapitecBankTransaction>(transaction);
        }

        /// <inheritdoc />
        public async Task<CapitecBankTransaction> ClearTransactionCategoryOverrideAsync(
            int transactionId,
            bool applyToMatchingTransactions = false,
            CancellationToken ct = default)
        {
            var transaction = await GetEditableTransactionAsync(transactionId, ct);

            if (applyToMatchingTransactions)
            {
                await UpdateMatchingTransactionCategoryOverridesAsync(
                    transaction.Description,
                    transaction.Classification.Name,
                    null,
                    ct);
            }

            transaction.CategoryOverride = null;
            await _db.SaveChangesAsync(ct);
            return _mapper.Map<CapitecBankTransaction>(transaction);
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
            CapitecBankTransactionFilter filter,
            CancellationToken ct = default)
        {
            _logger.LogDebug("Getting Capitec transaction summaries.");

            filter ??= new CapitecBankTransactionFilter();

            var transactions = await BuildQuery(filter)
                .Include(transaction => transaction.Statement)
                .ThenInclude(statement => statement.Account)
                .Include(transaction => transaction.Classification)
                .ToListAsync(ct);

            var summaryTransactions = ApplyMonetaryFilters(RemoveDuplicateTransactions(transactions), filter)
                .Select(transaction => new CapitecSummaryTransaction(
                    transaction.Statement.Account.AccountNumber,
                    transaction.Date,
                    transaction.DescriptionOverride ?? transaction.Description,
                    transaction.CategoryOverride ?? transaction.Classification.Name,
                    transaction.MoneyIn,
                    transaction.MoneyOut,
                    transaction.Fee))
                .ToList();

            var matchedIndexes = CapitecInternalTransferMatcher.FindMatchedIndexes(
                summaryTransactions
                    .Select((transaction, index) => new CapitecInternalTransferCandidate(
                        index,
                        transaction.AccountNumber,
                        transaction.Date,
                        transaction.Description,
                        Math.Abs(transaction.MoneyIn ?? transaction.MoneyOut ?? 0m),
                        transaction.MoneyIn.HasValue && transaction.MoneyIn.Value != 0m))
                    .ToList());
            var aggregateTransactions = summaryTransactions
                .Where((_, index) => !matchedIndexes.Contains(index))
                .ToList();

            var moneyIn = BuildMoneyInSummary(aggregateTransactions);
            var moneyOut = BuildMoneyOutSummary(aggregateTransactions);
            var fees = BuildFeesSummary(aggregateTransactions);

            var summaries = new List<TransactionSummary>();
            AddIfNotEmpty(summaries, moneyIn);
            AddIfNotEmpty(summaries, moneyOut);
            AddIfNotEmpty(summaries, fees);

            if (summaries.Count > 0)
            {
                summaries.Add(new TransactionSummary(
                    "Net movement",
                    moneyIn.Total - moneyOut.Total - fees.Total,
                    new[]
                    {
                        new TransactionSummaryItem("Money in", moneyIn.Total),
                        new TransactionSummaryItem("Money out", moneyOut.Total),
                        new TransactionSummaryItem("Fees", fees.Total)
                    }));
            }

            return summaries;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<string>> GetTransactionCategoriesAsync(CancellationToken ct = default, bool includeOverrides = false)
        {
            var userId = _currentUser.UserId;

            var userCategories = await _db.Classifications
                .AsNoTracking()
                .Where(classification => classification.UserId == userId)
                .Select(classification => classification.Name)
                .ToListAsync(ct);
            var transactionCategories = await _db.Transactions
                .AsNoTracking()
                .Where(transaction => transaction.Statement.Account.UserId == userId)
                .Select(transaction => transaction.Classification.Name)
                .Distinct()
                .ToListAsync(ct);

            if (includeOverrides)
            {
                var overrides = await _db.Transactions
                    .AsNoTracking()
                    .Where(transaction => transaction.Statement.Account.UserId == userId
                        && transaction.CategoryOverride != null
                        && !transaction.SplitTransactions.Any())
                    .Select(transaction => transaction.CategoryOverride!)
                    .Distinct()
                    .ToListAsync(ct);
                transactionCategories.AddRange(overrides);
            }

            return userCategories
                .Concat(transactionCategories)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(classification => classification)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<string>> GetTransactionDescriptionsAsync(CancellationToken ct = default)
        {
            var userId = _currentUser.UserId;

            return await _db.Transactions
                .AsNoTracking()
                .Where(transaction => transaction.Statement.Account.UserId == userId)
                .Select(transaction => transaction.DescriptionOverride ?? transaction.Description)
                .Distinct()
                .OrderBy(description => description)
                .ToListAsync(ct);
        }

        /// <inheritdoc />
        public async Task DeleteUserDataAsync(string userId, CancellationToken ct = default)
        {
            _logger.LogInformation("Deleting Capitec data for {UserId}.", userId);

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
                await _db.Classifications
                    .Where(classification => classification.UserId == userId)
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
                var summaryIds = await _db.StatementIssuedSummaries
                    .Where(summary => statementIds.Contains(summary.StatementId))
                    .Select(summary => summary.Id)
                    .ToListAsync(ct);

                if (summaryIds.Count > 0)
                {
                    await _db.StatementIssuedSummaryItems
                        .Where(item => summaryIds.Contains(item.StatementIssuedSummaryId))
                        .ExecuteDeleteAsync(ct);
                }

                await _db.StatementIssuedSummaries
                    .Where(summary => statementIds.Contains(summary.StatementId))
                    .ExecuteDeleteAsync(ct);

                await _db.Transactions
                    .Where(transaction => statementIds.Contains(transaction.StatementId))
                    .ExecuteDeleteAsync(ct);

                await _db.Statements
                    .Where(statement => statementIds.Contains(statement.Id))
                    .ExecuteDeleteAsync(ct);
            }

            await _db.Accounts
                .Where(account => accountIds.Contains(account.Id))
                .ExecuteDeleteAsync(ct);

            await _db.Classifications
                .Where(classification => classification.UserId == userId)
                .ExecuteDeleteAsync(ct);

            await _db.TransactionNameRules
                .Where(rule => rule.UserId == userId)
                .ExecuteDeleteAsync(ct);
        }

        private IQueryable<CapitecTransactionEntity> BuildQuery(CapitecBankTransactionFilter filter)
        {
            var userId = _currentUser.UserId;
            var query = _db.Transactions
                .AsNoTracking()
                .Where(transaction => transaction.Statement.Account.UserId == userId);

            if (!filter.IncludeSplitParents)
                query = query.Where(transaction => !transaction.SplitTransactions.Any());

            var accountType = Clean(filter.AccountType);
            if (accountType != null)
            {
                query = IsTransactionAccountFilter(accountType)
                    ? query.Where(transaction =>
                        EF.Functions.ILike(transaction.Statement.Account.AccountType.Name, "%main%") ||
                        EF.Functions.ILike(transaction.Statement.Account.AccountType.Name, "%transa%"))
                    : query.Where(transaction => transaction.Statement.Account.AccountType.Name == accountType);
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

            var description = Clean(filter.Description);
            if (description != null)
            {
                var descriptionSearch = description.ToLower();
                query = query.Where(transaction =>
                    (transaction.DescriptionOverride ?? transaction.Description).ToLower().Contains(descriptionSearch));
            }

            var classification = Clean(filter.Classification);
            if (classification != null)
            {
                query = query.Where(transaction => (transaction.CategoryOverride ?? transaction.Classification.Name) == classification);
            }

            return query;
        }

        private static IEnumerable<CapitecTransactionEntity> RemoveDuplicateTransactions(
            IEnumerable<CapitecTransactionEntity> transactions)
        {
            return transactions
                .GroupBy(transaction => new
                {
                    transaction.Statement.AccountId,
                    transaction.Date,
                    transaction.Description,
                    Classification = transaction.CategoryOverride ?? transaction.Classification.Name,
                    transaction.MoneyIn,
                    transaction.MoneyOut,
                    transaction.Fee,
                    transaction.Balance
                    , SplitChildId = transaction.ParentTransactionId.HasValue ? transaction.Id : 0
                })
                .Select(group => group.OrderBy(transaction => transaction.Id).First());
        }

        private static IEnumerable<CapitecTransactionEntity> ApplyMonetaryFilters(
            IEnumerable<CapitecTransactionEntity> transactions,
            CapitecBankTransactionFilter filter)
        {
            return transactions
                .Where(transaction => !filter.MinimumMoneyIn.HasValue || transaction.MoneyIn >= filter.MinimumMoneyIn.Value)
                .Where(transaction => !filter.MaximumMoneyIn.HasValue || transaction.MoneyIn <= filter.MaximumMoneyIn.Value)
                .Where(transaction => !filter.MinimumMoneyOut.HasValue || -transaction.MoneyOut >= filter.MinimumMoneyOut.Value)
                .Where(transaction => !filter.MaximumMoneyOut.HasValue || -transaction.MoneyOut <= filter.MaximumMoneyOut.Value)
                .Where(transaction => !filter.MinimumFee.HasValue || -transaction.Fee >= filter.MinimumFee.Value)
                .Where(transaction => !filter.MaximumFee.HasValue || -transaction.Fee <= filter.MaximumFee.Value)
                .Where(transaction => !filter.MinimumBalance.HasValue || transaction.Balance >= filter.MinimumBalance.Value)
                .Where(transaction => !filter.MaximumBalance.HasValue || transaction.Balance <= filter.MaximumBalance.Value);
        }

        private static IOrderedEnumerable<CapitecTransactionEntity> ApplySort(
            IEnumerable<CapitecTransactionEntity> query,
            CapitecBankTransactionSort sort)
        {
            var ordered = sort.SortBy switch
            {
                CapitecBankTransactionSortBy.Description => Sort(query, sort.Direction, transaction => transaction.DescriptionOverride ?? transaction.Description),
                CapitecBankTransactionSortBy.Classification => Sort(query, sort.Direction, transaction => transaction.CategoryOverride ?? transaction.Classification.Name),
                CapitecBankTransactionSortBy.MoneyIn => Sort(query, sort.Direction, transaction => transaction.MoneyIn),
                CapitecBankTransactionSortBy.MoneyOut => Sort(query, sort.Direction, transaction => transaction.MoneyOut),
                CapitecBankTransactionSortBy.Fee => Sort(query, sort.Direction, transaction => transaction.Fee),
                CapitecBankTransactionSortBy.Balance => Sort(query, sort.Direction, transaction => transaction.Balance),
                _ => Sort(query, sort.Direction, transaction => transaction.Date)
            };

            return ordered.ThenBy(transaction => transaction.Id);
        }

        private static IOrderedEnumerable<CapitecTransactionEntity> Sort<TKey>(
            IEnumerable<CapitecTransactionEntity> query,
            TransactionSortDirection direction,
            Func<CapitecTransactionEntity, TKey> keySelector)
        {
            return direction == TransactionSortDirection.Descending
                ? query.OrderByDescending(keySelector)
                : query.OrderBy(keySelector);
        }

        private static TransactionSummary BuildMoneyInSummary(
            IReadOnlyList<CapitecSummaryTransaction> transactions)
        {
            var items = transactions
                .Where(transaction => transaction.MoneyIn.HasValue && transaction.MoneyIn.Value != 0m)
                .GroupBy(transaction => transaction.Classification)
                .Select(group => new TransactionSummaryItem(
                    group.Key,
                    group.Sum(transaction => transaction.MoneyIn ?? 0m)))
                .OrderByDescending(item => item.Amount)
                .ToList();

            return new TransactionSummary("Money in", items.Sum(item => item.Amount), items);
        }

        private static TransactionSummary BuildMoneyOutSummary(
            IReadOnlyList<CapitecSummaryTransaction> transactions)
        {
            var items = transactions
                .Where(transaction => transaction.MoneyOut.HasValue && transaction.MoneyOut.Value != 0m)
                .GroupBy(transaction => transaction.Classification)
                .Select(group => new TransactionSummaryItem(
                    group.Key,
                    group.Sum(transaction => -(transaction.MoneyOut ?? 0m))))
                .OrderByDescending(item => item.Amount)
                .ToList();

            return new TransactionSummary("Money out", items.Sum(item => item.Amount), items);
        }

        private static TransactionSummary BuildFeesSummary(
            IReadOnlyList<CapitecSummaryTransaction> transactions)
        {
            var items = transactions
                .Where(transaction => transaction.Fee.HasValue && transaction.Fee.Value != 0m)
                .GroupBy(transaction => transaction.Classification)
                .Select(group => new TransactionSummaryItem(
                    group.Key,
                    group.Sum(transaction => -(transaction.Fee ?? 0m))))
                .OrderByDescending(item => item.Amount)
                .ToList();

            return new TransactionSummary("Fees", items.Sum(item => item.Amount), items);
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

        private async Task<CapitecClassificationEntity> GetCustomTransactionCategoryAsync(
            int categoryId,
            CancellationToken ct)
        {
            return await _db.Classifications
                .Where(classification =>
                    classification.Id == categoryId &&
                    classification.UserId == _currentUser.UserId &&
                    !classification.Transactions.Any(transaction => transaction.ParentTransactionId == null))
                .FirstOrDefaultAsync(ct)
                ?? throw new InvalidOperationException("Custom Capitec category not found.");
        }

        private async Task<CapitecTransactionEntity> GetEditableTransactionAsync(
            int transactionId,
            CancellationToken ct)
        {
            return await _db.Transactions
                .Include(transaction => transaction.Statement)
                .ThenInclude(statement => statement.Account)
                .Include(transaction => transaction.Classification)
                .SingleOrDefaultAsync(transaction =>
                    transaction.Id == transactionId &&
                    transaction.Statement.Account.UserId == _currentUser.UserId, ct)
                ?? throw new InvalidOperationException("The selected transaction could not be found.");
        }

        private async Task<IReadOnlyDictionary<string, CapitecClassificationEntity>> ResolveSplitCategoriesAsync(
            IReadOnlyList<ValidatedTransactionSplitChild> children,
            CancellationToken ct)
        {
            var names = children.Select(child => child.Category).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var categories = await _db.Classifications
                .Where(classification =>
                    names.Contains(classification.Name) &&
                    (classification.UserId == _currentUser.UserId ||
                     classification.Transactions.Any(transaction => transaction.Statement.Account.UserId == _currentUser.UserId)))
                .ToListAsync(ct);

            var result = categories
                .GroupBy(category => category.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
            if (result.Count != names.Count)
                throw new InvalidOperationException("Choose a valid Capitec transaction category for every split child.");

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
                .Include(transaction => transaction.Classification)
                .Where(transaction =>
                    transaction.Statement.Account.UserId == _currentUser.UserId)
                .ToListAsync(ct);

            foreach (var transaction in transactions.Where(transaction =>
                NormalizeMatchText(transaction.Description) == normalizedDescription &&
                string.Equals(transaction.Classification.Name, category, StringComparison.OrdinalIgnoreCase)))
            {
                transaction.CategoryOverride = categoryOverride;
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
                .Include(transaction => transaction.Classification)
                .Where(transaction =>
                    transaction.Statement.Account.UserId == _currentUser.UserId)
                .ToListAsync(ct);

            foreach (var transaction in transactions.Where(transaction =>
                NormalizeMatchText(transaction.Description) == normalizedDescription &&
                string.Equals(transaction.Classification.Name, category, StringComparison.OrdinalIgnoreCase)))
            {
                transaction.DescriptionOverride = descriptionOverride;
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
                NormalizeMatchText(transaction.Description) == normalizedDescription))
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
                NormalizeMatchText(transaction.Description) == normalizedDescription &&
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
                _db.TransactionNameRules.Add(new CapitecNameRuleEntity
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
                _db.TransactionCategoryOverrideRules.Add(new CapitecCategoryOverrideRuleEntity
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

        private static IReadOnlyList<string> Clean(IReadOnlyCollection<string>? values)
        {
            return values?
                .Select(Clean)
                .Where(value => value != null)
                .Select(value => value!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList() ?? [];
        }

        private static bool IsTransactionAccountFilter(string value)
        {
            return value.Contains("transa", StringComparison.OrdinalIgnoreCase) ||
                value.Contains("main", StringComparison.OrdinalIgnoreCase);
        }

        private static DateTime AsUtcDate(DateTime value)
        {
            return DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);
        }

        private static decimal GetCapitecCreditLimit(DataAccess.Banks.Capitec.Entities.Statement statement)
        {
            return Math.Max(statement.AvailableBalance + Math.Abs(statement.ClosingBalance), 0m);
        }

        private static IReadOnlyList<BankCreditUtilizationPoint> BuildCapitecTransactionUtilizationPoints(
            IEnumerable<DataAccess.Banks.Capitec.Entities.Statement> statements,
            decimal creditLimit)
        {
            var orderedStatements = statements
                .OrderBy(statement => statement.ToDate)
                .ThenBy(statement => statement.Id)
                .ToList();
            var openingStatement = orderedStatements.FirstOrDefault();
            if (openingStatement == null)
            {
                return [];
            }

            var checkpointByMonth = orderedStatements
                .GroupBy(statement => new DateTime(statement.ToDate.Year, statement.ToDate.Month, 1))
                .ToDictionary(
                    group => group.Key,
                    group => group.OrderByDescending(statement => statement.ToDate).ThenByDescending(statement => statement.Id).First());
            var transactions = orderedStatements
                .SelectMany(statement => statement.Transactions)
                .Where(transaction => !transaction.ParentTransactionId.HasValue)
                .OrderBy(transaction => transaction.Date)
                .ThenBy(transaction => transaction.Id)
                .ToList();

            var firstMonth = new[]
            {
                new DateTime(openingStatement.FromDate.Year, openingStatement.FromDate.Month, 1),
                transactions.Count == 0
                    ? new DateTime(openingStatement.ToDate.Year, openingStatement.ToDate.Month, 1)
                    : new DateTime(transactions.Min(transaction => transaction.Date).Year, transactions.Min(transaction => transaction.Date).Month, 1)
            }.Min();
            var lastMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var latestDataMonth = new[]
            {
                new DateTime(orderedStatements.Max(statement => statement.ToDate).Year, orderedStatements.Max(statement => statement.ToDate).Month, 1),
                transactions.Count == 0
                    ? new DateTime(openingStatement.ToDate.Year, openingStatement.ToDate.Month, 1)
                    : new DateTime(transactions.Max(transaction => transaction.Date).Year, transactions.Max(transaction => transaction.Date).Month, 1)
            }.Max();
            if (latestDataMonth > lastMonth)
            {
                lastMonth = latestDataMonth;
            }

            var points = new List<BankCreditUtilizationPoint>();
            var utilized = Math.Abs(openingStatement.OpeningBalance);
            for (var month = firstMonth; month <= lastMonth; month = month.AddMonths(1))
            {
                var monthEndExclusive = month.AddMonths(1);
                var transactionStartExclusive = month == firstMonth
                    ? openingStatement.FromDate.Date
                    : month.AddDays(-1);
                if (checkpointByMonth.TryGetValue(month, out var checkpointStatement))
                {
                    utilized = Math.Abs(checkpointStatement.ClosingBalance);
                    transactionStartExclusive = checkpointStatement.ToDate.Date;
                }

                utilized += transactions
                    .Where(transaction => transaction.Date.Date > transactionStartExclusive &&
                        transaction.Date.Date < monthEndExclusive)
                    .Sum(transaction =>
                        Math.Abs(transaction.MoneyOut ?? 0m) +
                        Math.Abs(transaction.Fee ?? 0m) -
                        Math.Abs(transaction.MoneyIn ?? 0m));
                utilized = Math.Max(utilized, 0m);

                points.Add(new BankCreditUtilizationPoint(month, utilized, creditLimit));
            }

            return points;
        }

        private sealed record CapitecSummaryTransaction(
            string AccountNumber,
            DateTime Date,
            string Description,
            string Classification,
            decimal? MoneyIn,
            decimal? MoneyOut,
            decimal? Fee);
    }
}
