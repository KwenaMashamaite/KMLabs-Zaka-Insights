using System.Globalization;
using System.Text.RegularExpressions;
using System.Transactions;
using AutoMapper;
using KMLabs.Queueing.Interfaces;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Models.Budgets;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Budgets.Context;
using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Banking.Discovery;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DTOs.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using BudgetComponentEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetComponent;
using BudgetItemEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetItem;
using BudgetRuleEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetRule;
using BudgetEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.Budget;
using EntityDescriptionMatchType = KMLabs.ZakaInsights.DataAccess.Rules.DescriptionMatchType;
using TransactionCategoryComponentEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.TransactionCategoryComponent;
using TransactionCategoryEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.TransactionCategory;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class BudgetService : IBudgetService, IBudgetWriteSnapshotReader, IBudgetPeriodAutomationService
    {
        /// <inheritdoc />
        public Task<T> InWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct) =>
            KMLabs.ZakaInsights.Application.Services.ApplicationWriteTransaction.RunAsync(_budgetsDb, write, isApplied, ct);

        private const string SystemBudgetName = "Unallocated transactions";
        private const string IncomeSystemBudgetName = "Other Income";
        private const string SalaryCategoryName = "Salary";
        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-ZA");

        private readonly BudgetsDbContext _budgetsDb;
        private readonly CategorizationDbContext _categorizationDb;
        private readonly ICapitecBankService _capitecBankService;
        private readonly IDiscoveryBankService _discoveryBankService;
        private readonly ITransactionCategorizationService _transactionCategorizationService;
        private readonly ISalaryService _salaryService;
        private readonly IUserSettingsService _userSettingsService;
        private readonly ITransferRuleService _transferRuleService;
        private readonly IBudgetPeriodNotificationService _budgetPeriodNotificationService;
        private readonly IMessageQueuePublisher _messageQueuePublisher;
        private readonly BudgetFinalizationQueueOptions _budgetFinalizationQueueOptions;
        private readonly ICurrentUserContext _currentUser;
        private readonly ILogger<BudgetService> _logger;
        private readonly IMapper _mapper;

        /// <summary>
        /// Creates a new budget service.
        /// </summary>
        /// <param name="budgetsDb">The budgets data context.</param>
        /// <param name="categorizationDb">The categorization data context.</param>
        /// <param name="capitecBankService">The Capitec Bank service.</param>
        /// <param name="discoveryBankService">The Discovery Bank service.</param>
        /// <param name="transactionCategorizationService">The transaction categorization service.</param>
        /// <param name="salaryService">The service that provides imported payslip information.</param>
        /// <param name="userSettingsService">The user settings service.</param>
        /// <param name="transferRuleService">The service that provides customer-defined transfer rules.</param>
        /// <param name="budgetPeriodNotificationService">The budget period notification service.</param>
        /// <param name="messageQueuePublisher">The publisher used for post-finalization document and email work.</param>
        /// <param name="budgetFinalizationQueueOptions">The finalized-budget queue configuration.</param>
        /// <param name="currentUser">The signed-in user context.</param>
        /// <param name="logger">The logger used for budget diagnostics.</param>
        /// <param name="mapper">The object mapper.</param>
        public BudgetService(
            BudgetsDbContext budgetsDb,
            CategorizationDbContext categorizationDb,
            ICapitecBankService capitecBankService,
            IDiscoveryBankService discoveryBankService,
            ITransactionCategorizationService transactionCategorizationService,
            ISalaryService salaryService,
            IUserSettingsService userSettingsService,
            ITransferRuleService transferRuleService,
            IBudgetPeriodNotificationService budgetPeriodNotificationService,
            IMessageQueuePublisher messageQueuePublisher,
            IOptions<BudgetFinalizationQueueOptions> budgetFinalizationQueueOptions,
            ICurrentUserContext currentUser,
            ILogger<BudgetService> logger,
            IMapper mapper)
        {
            _budgetsDb = budgetsDb;
            _categorizationDb = categorizationDb;
            _capitecBankService = capitecBankService;
            _discoveryBankService = discoveryBankService;
            _transactionCategorizationService = transactionCategorizationService;
            _salaryService = salaryService;
            _userSettingsService = userSettingsService;
            _transferRuleService = transferRuleService;
            _budgetPeriodNotificationService = budgetPeriodNotificationService;
            _messageQueuePublisher = messageQueuePublisher;
            _budgetFinalizationQueueOptions = budgetFinalizationQueueOptions.Value;
            _currentUser = currentUser;
            _logger = logger;
            _mapper = mapper;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetItem>> GetBudgetItemsAsync(CancellationToken ct = default)
        {
            return await GetBudgetItemsAsync(null, null, ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetItem>> GetBudgetItemsAsync(
            DateTime? budgetMonth,
            string? name,
            CancellationToken ct = default)
        {
            await EnsureStartedBudgetPeriodsAsync(ct);
            return await ReadBudgetItemsCoreAsync(budgetMonth, name, ct);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<BudgetItem>> ReadBudgetItemsForApprovalAsync(DateTime? month, CancellationToken ct = default)
        {
            return ReadBudgetItemsCoreAsync(month, null, ct);
        }

        private async Task<IReadOnlyList<BudgetItem>> ReadBudgetItemsCoreAsync(
            DateTime? budgetMonth, string? name, CancellationToken ct)
        {
            var query = BudgetItemsForRead();

            if (budgetMonth.HasValue)
            {
                var month = AsUtcMonth(budgetMonth.Value);
                query = query.Where(budgetItem => budgetItem.BudgetMonth == month);
            }

            if (!string.IsNullOrWhiteSpace(name))
            {
                var normalizedName = name.Trim().ToUpperInvariant();
                query = query.Where(budgetItem => budgetItem.Name.ToUpper() == normalizedName);
            }

            var budgets = await query
                .OrderBy(budgetItem => budgetItem.IsSystemGenerated)
                .ThenBy(budgetItem => budgetItem.Name)
                .ToListAsync(ct);

            return await MapBudgetItemsAsync(budgets, ct);
        }

        private IQueryable<BudgetItemEntity> BudgetItemsForRead()
        {
            return _budgetsDb.BudgetItems
                .AsNoTracking()
                .Include(budgetItem => budgetItem.Budget)
                .Include(budgetItem => budgetItem.Rules)
                .Include(budgetItem => budgetItem.Components)
                    .ThenInclude(component => component.ChildBudgetItem)
                .Include(budgetItem => budgetItem.ParentComponents)
                    .ThenInclude(component => component.ParentBudgetItem)
                .Where(budgetItem => budgetItem.UserId == _currentUser.UserId);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetPeriodOption>> GetBudgetPeriodOptionsAsync(CancellationToken ct = default)
        {
            var budgets = await _budgetsDb.Budgets
                .AsNoTracking()
                .Where(budget => budget.UserId == _currentUser.UserId)
                .Select(budget => new { budget.Id, budget.PayDay, budget.IsFinalized, budget.FromMonth, budget.ToMonth })
                .ToListAsync(ct);
            var options = new List<BudgetPeriodOption>();

            foreach (var budget in budgets)
            {
                for (var month = budget.FromMonth; month <= budget.ToMonth; month = month.AddMonths(1))
                {
                    var period = GetBudgetPeriod(month, budget.PayDay);
                    options.Add(new BudgetPeriodOption(budget.Id, AsUtcMonth(month), period.Start, period.End,
                        budget.IsFinalized, budget.FromMonth, budget.ToMonth));
                }
            }

            return options.OrderByDescending(option => option.Month).ThenByDescending(option => option.Id).ToList();
        }

        /// <inheritdoc />
        public async Task<Budget?> GetBudgetPeriodAsync(int id, DateTime budgetMonth, CancellationToken ct = default)
        {
            var month = AsUtcMonth(budgetMonth);
            var budget = await _budgetsDb.Budgets
                .AsNoTracking()
                .SingleOrDefaultAsync(candidate => candidate.Id == id && candidate.UserId == _currentUser.UserId &&
                    candidate.FromMonth <= month && candidate.ToMonth >= month, ct);

            if (budget == null)
            {
                return null;
            }

            await EnsureSelectedBudgetPeriodStartedAsync(budget.Id, month, ct);
            return await MapBudgetMonthAsync(budget, month, ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetItem>> GetBudgetItemsForPeriodAsync(
            int budgetId, DateTime budgetMonth, CancellationToken ct = default)
        {
            var month = AsUtcMonth(budgetMonth);
            await EnsureSelectedBudgetPeriodStartedAsync(budgetId, month, ct);

            var items = await BudgetItemsForRead()
                .Where(item => item.BudgetId == budgetId && item.BudgetMonth == month)
                .OrderBy(item => item.IsSystemGenerated)
                .ThenBy(item => item.Name)
                .ToListAsync(ct);
            return await MapBudgetItemsAsync(items, ct);
        }

        /// <inheritdoc />
        public async Task<BudgetItem?> GetBudgetItemAsync(
            int id, int budgetId, DateTime budgetMonth, CancellationToken ct = default)
        {
            var month = AsUtcMonth(budgetMonth);
            var item = await BudgetItemsForRead().SingleOrDefaultAsync(candidate =>
                candidate.Id == id && candidate.BudgetId == budgetId && candidate.BudgetMonth == month, ct);
            if (item == null)
            {
                return null;
            }

            return (await MapBudgetItemsAsync([item], ct)).Single();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetItem>?> GetRecurringBudgetItemHistoryAsync(
            int id, int budgetId, DateTime budgetMonth, CancellationToken ct = default)
        {
            var month = AsUtcMonth(budgetMonth);
            var item = await BudgetItemsForRead().SingleOrDefaultAsync(candidate =>
                candidate.Id == id && candidate.BudgetId == budgetId && candidate.BudgetMonth == month, ct);
            if (item == null)
            {
                return null;
            }

            if (!item.IsRecurring || item.IsSystemGenerated)
            {
                return [];
            }

            var normalizedName = item.Name.Trim().ToUpperInvariant();
            var parent = item.ParentComponents.FirstOrDefault(component => !component.IsExcluded)?.ParentBudgetItem;
            var history = BudgetItemsForRead().Where(candidate =>
                candidate.IsRecurring && !candidate.IsSystemGenerated &&
                candidate.BudgetId.HasValue && candidate.BudgetMonth.HasValue &&
                candidate.Name.ToUpper() == normalizedName);
            if (parent == null)
            {
                history = history.Where(candidate => !candidate.ParentComponents.Any(component => !component.IsExcluded));
            }
            else
            {
                var parentName = parent.Name.ToUpperInvariant();
                history = history.Where(candidate => candidate.ParentComponents.Any(component =>
                    !component.IsExcluded && component.ParentBudgetItem.Name.ToUpper() == parentName));
            }

            return await MapBudgetItemsAsync(await history.OrderByDescending(candidate => candidate.BudgetMonth).ToListAsync(ct), ct);
        }

        /// <inheritdoc />
        public async Task<CurrentBudgetStatus> GetCurrentBudgetStatusAsync(CancellationToken ct = default)
        {
            var today = GetCurrentBudgetDate();
            var todayMonth = AsUtcMonth(today);
            var nextMonth = todayMonth.AddMonths(1);
            var candidates = await _budgetsDb.Budgets
                .AsNoTracking()
                .Where(budget => budget.UserId == _currentUser.UserId &&
                    budget.FromMonth <= nextMonth && budget.ToMonth >= todayMonth)
                .ToListAsync(ct);

            var selected = candidates
                .Select(budget => (Budget: budget, Month: GetActiveBudgetMonth(budget, today)))
                .Where(period => period.Month.HasValue)
                .OrderByDescending(period => period.Month)
                .ThenByDescending(period => period.Budget.Id)
                .FirstOrDefault();
            if (selected.Budget == null || !selected.Month.HasValue)
            {
                return new CurrentBudgetStatus(null, false);
            }

            var month = selected.Month.Value;
            await EnsureSelectedBudgetPeriodStartedAsync(selected.Budget.Id, month, ct);
            var budget = await MapBudgetMonthAsync(selected.Budget, month, ct);
            var items = await BudgetItemsForRead()
                .Where(item => item.BudgetId == selected.Budget.Id && item.BudgetMonth == month)
                .Where(item => !item.ParentComponents.Any(component => !component.IsExcluded))
                .ToListAsync(ct);

            foreach (var item in items)
            {
                var transactions = await GetMatchingTransactionsAsync(item, ct);
                if (transactions.Sum(transaction => transaction.Amount) > item.Amount)
                {
                    return new CurrentBudgetStatus(budget, true);
                }
            }

            return new CurrentBudgetStatus(budget, false);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetPeriodInfo>> GetBudgetPeriodsAsync(
            CancellationToken ct = default)
        {
            await EnsureStartedBudgetPeriodsAsync(ct);

            var budgets = await _budgetsDb.Budgets
                .AsNoTracking()
                .Where(budget => budget.UserId == _currentUser.UserId)
                .Select(budget => new
                {
                    budget.Id,
                    budget.PayDay,
                    budget.FromMonth,
                    budget.ToMonth
                })
                .ToListAsync(ct);
            var periods = new List<BudgetPeriodInfo>();

            foreach (var budget in budgets)
            {
                for (var month = budget.FromMonth; month <= budget.ToMonth; month = month.AddMonths(1))
                {
                    var normalizedMonth = AsUtcMonth(month);
                    var period = GetBudgetPeriod(normalizedMonth, budget.PayDay);
                    periods.Add(new BudgetPeriodInfo(
                        budget.Id,
                        normalizedMonth,
                        period.Start,
                        period.End));
                }
            }

            return periods
                .OrderByDescending(period => period.Month)
                .ThenByDescending(period => period.Id)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetItemSpendSummary>> GetBudgetItemSpendSummariesAsync(
            DateTime fromBudgetMonth,
            DateTime toBudgetMonth,
            CancellationToken ct = default)
        {
            await EnsureStartedBudgetPeriodsAsync(ct);

            var fromMonth = AsUtcMonth(fromBudgetMonth);
            var toMonth = AsUtcMonth(toBudgetMonth);
            if (fromMonth > toMonth)
            {
                throw new InvalidOperationException(
                    "The first budget month cannot be after the final budget month.");
            }

            var budgetItems = await _budgetsDb.BudgetItems
                .AsNoTracking()
                .Include(budgetItem => budgetItem.Rules)
                .Include(budgetItem => budgetItem.Components)
                    .ThenInclude(component => component.ChildBudgetItem)
                .Where(budgetItem => budgetItem.UserId == _currentUser.UserId)
                .Where(budgetItem => budgetItem.BudgetId.HasValue)
                .Where(budgetItem => budgetItem.BudgetMonth.HasValue)
                .Where(budgetItem => budgetItem.BudgetMonth >= fromMonth)
                .Where(budgetItem => budgetItem.BudgetMonth <= toMonth)
                .Where(budgetItem => !budgetItem.IsSystemGenerated)
                .Where(budgetItem => !budgetItem.ParentComponents.Any(component => !component.IsExcluded))
                .AsSplitQuery()
                .OrderBy(budgetItem => budgetItem.BudgetMonth)
                .ThenBy(budgetItem => budgetItem.Name)
                .ToListAsync(ct);
            var result = new List<BudgetItemSpendSummary>(budgetItems.Count);

            foreach (var budgetItem in budgetItems)
            {
                var transactions = await GetMatchingTransactionsAsync(budgetItem, ct);
                result.Add(new BudgetItemSpendSummary(
                    budgetItem.Id,
                    budgetItem.BudgetId!.Value,
                    budgetItem.BudgetMonth!.Value,
                    budgetItem.Name,
                    budgetItem.Amount,
                    transactions.Sum(transaction => transaction.Amount),
                    budgetItem.IsMinimumAmount,
                    budgetItem.TransactionCategoryName));
            }

            return result;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<Budget>> GetBudgetsAsync(CancellationToken ct = default)
        {
            await EnsureStartedBudgetPeriodsAsync(ct);
            return await ReadBudgetsForApprovalAsync(ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<Budget>> ReadBudgetsForApprovalAsync(CancellationToken ct = default)
        {
            var budgets = await _budgetsDb.Budgets
                .AsNoTracking()
                .Where(budgetPeriod => budgetPeriod.UserId == _currentUser.UserId)
                .OrderByDescending(budgetPeriod => budgetPeriod.FromMonth)
                .ToListAsync(ct);

            return await MapBudgetsAsync(budgets, ct);
        }

        /// <inheritdoc />
        public async Task<BudgetPeriodProposal> GetBudgetPeriodProposalAsync(
            DateTime budgetMonth,
            CancellationToken ct = default)
        {
            var normalizedBudgetMonth = AsUtcMonth(budgetMonth);
            var requiredPaySlipMonth = normalizedBudgetMonth.AddMonths(-1);
            var paySlip = await _salaryService.GetPaySlipAsync(requiredPaySlipMonth, ct);
            var salaryIncome = paySlip?.NettPay ?? 0m;

            var latestEarlierBudgetMonth = await _budgetsDb.Budgets
                .AsNoTracking()
                .Where(budget => budget.UserId == _currentUser.UserId &&
                    budget.IsCommitted && budget.FromMonth < normalizedBudgetMonth)
                .OrderByDescending(budget => budget.ToMonth)
                .Select(budget => (DateTime?)budget.ToMonth)
                .FirstOrDefaultAsync(ct);

            var recurringItems = await ReadRecurringBudgetItemsAsync(_currentUser.UserId, normalizedBudgetMonth, ct);
            var parentIds = recurringItems.SelectMany(parent => parent.Components
                .Where(component => !component.IsExcluded)
                .Select(component => (component.ChildBudgetItemId, ParentId: parent.Id)))
                .ToLookup(component => component.ChildBudgetItemId, component => component.ParentId);

            return new BudgetPeriodProposal(
                normalizedBudgetMonth,
                Math.Max(0m, salaryIncome),
                latestEarlierBudgetMonth.HasValue && latestEarlierBudgetMonth.Value < requiredPaySlipMonth,
                recurringItems.Select(item => new RecurringBudgetItemProposal(
                    item.Id, item.Name, item.Amount, parentIds[item.Id].Select(id => (int?)id).FirstOrDefault())).ToList());
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<Budget>> CreateBudgetAsync(
            CreateBudgetRequest request,
            CancellationToken ct = default)
        {
            var (fromMonth, toMonth) = ValidateBudgetRequest(
                request.Amount,
                request.PayDay,
                request.FromMonth,
                request.ToMonth);
            if (fromMonth != toMonth)
            {
                throw new InvalidOperationException(
                    "Create one budget period at a time.");
            }

            if (!request.Confirmed)
            {
                throw new InvalidOperationException("Confirm the budget before saving it.");
            }

            await using var transaction = await _budgetsDb.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, ct);
            await EnsureBudgetMonthsAreAvailableAsync(fromMonth, toMonth, null, ct);
            var budget = new BudgetEntity
            {
                UserId = _currentUser.UserId,
                Amount = request.Amount,
                PayDay = request.PayDay,
                FromMonth = fromMonth,
                ToMonth = toMonth,
                IsCommitted = true,
                CreatedAtUtc = DateTime.UtcNow
            };

            _budgetsDb.Budgets.Add(budget);
            await _budgetsDb.SaveChangesAsync(ct);
            var recurringBudgetCount = await CreateRecurringBudgetsAsync(budget, fromMonth, request.RecurringItems, ct);
            var period = GetBudgetPeriod(fromMonth, budget.PayDay);
            var createdPeriod = period.Start <= GetCurrentBudgetDate()
                ? await CreateBudgetPeriodItemsAsync(budget, fromMonth, ct, recurringBudgetCount)
                : null;
            await _budgetsDb.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            if (createdPeriod != null)
            {
                await _budgetPeriodNotificationService.NotifyBudgetPeriodsCreatedAsync([createdPeriod], ct);
            }

            return await MapBudgetsAsync(new[] { budget }, ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<Budget>> UpdateBudgetAsync(
            int id,
            UpdateBudgetRequest request,
            CancellationToken ct = default)
        {
            var (fromMonth, toMonth) = ValidateBudgetRequest(
                request.Amount,
                request.PayDay,
                request.FromMonth,
                request.ToMonth);
            await EnsureBudgetMonthsAreAvailableAsync(fromMonth, toMonth, id, ct);

            var budget = await _budgetsDb.Budgets
                .FirstOrDefaultAsync(
                    item => item.Id == id &&
                        item.UserId == _currentUser.UserId,
                    ct);

            if (budget == null)
            {
                throw new InvalidOperationException("Budget not found.");
            }

            EnsureBudgetPeriodCanBeModified(budget);

            await EnsureBudgetCanBeUpdatedAsync(
                budget.Id,
                ct);

            budget.Amount = request.Amount;
            budget.PayDay = request.PayDay;
            budget.FromMonth = fromMonth;
            budget.ToMonth = toMonth;

            await _budgetsDb.SaveChangesAsync(ct);
            var createdPeriod = await CreateStartedBudgetPeriodsAsync(budget, GetCurrentBudgetDate(), ct);
            await _budgetsDb.SaveChangesAsync(ct);
            if (createdPeriod != null)
            {
                await _budgetPeriodNotificationService.NotifyBudgetPeriodsCreatedAsync([createdPeriod], ct);
            }

            return await MapBudgetsAsync(new[] { budget }, ct);
        }

        /// <inheritdoc />
        public async Task DeleteBudgetAsync(int id, CancellationToken ct = default)
        {
            var userId = _currentUser.UserId;
            await using var transaction = await _budgetsDb.Database.BeginTransactionAsync(ct);

            var ownedPeriod = _budgetsDb.Budgets.Where(budget => budget.Id == id && budget.UserId == userId);
            var isFinalized = await ownedPeriod.Select(budget => (bool?)budget.IsFinalized).SingleOrDefaultAsync(ct);
            if (!isFinalized.HasValue)
            {
                // Do not disclose whether the identifier belongs to another user.
                return;
            }

            if (isFinalized.Value)
            {
                throw new InvalidOperationException("A finalized budget can’t be deleted.");
            }

            var periodItems = _budgetsDb.BudgetItems.Where(item => item.BudgetId == id && item.UserId == userId);
            var periodItemIds = periodItems.Select(item => item.Id);
            var hasExternalParent = await _budgetsDb.BudgetComponents.AnyAsync(component =>
                periodItemIds.Contains(component.ChildBudgetItemId) &&
                !periodItemIds.Contains(component.ParentBudgetItemId), ct);
            if (hasExternalParent)
            {
                throw new InvalidOperationException("This budget contains items used by another budget and can’t be deleted.");
            }

            // Remove links before deleting any child item because the child foreign key is restrictive.
            await _budgetsDb.BudgetComponents
                .Where(component => periodItemIds.Contains(component.ParentBudgetItemId))
                .ExecuteDeleteAsync(ct);
            await periodItems.ExecuteDeleteAsync(ct);

            // Recheck the invariant in the DELETE itself. If finalization won the race,
            // disposing this transaction rolls back the item and link deletions.
            var deleted = await ownedPeriod.Where(budget => !budget.IsFinalized).ExecuteDeleteAsync(ct);
            if (deleted == 0)
            {
                if (await ownedPeriod.AnyAsync(budget => budget.IsFinalized, ct))
                {
                    throw new InvalidOperationException("A finalized budget can’t be deleted.");
                }

                return;
            }

            await transaction.CommitAsync(ct);
        }

        /// <inheritdoc />
        public async Task<Budget> FinalizeBudgetAsync(
            int id,
            CancellationToken ct = default)
        {
            var budget = await _budgetsDb.Budgets
                .FirstOrDefaultAsync(
                    item => item.Id == id && item.UserId == _currentUser.UserId,
                    ct)
                ?? throw new InvalidOperationException("Budget not found.");

            if (budget.IsFinalized)
            {
                return (await MapBudgetsAsync([budget], ct)).Single();
            }

            var period = GetBudgetPeriod(budget.FromMonth, budget.PayDay);
            if (GetCurrentBudgetDate().Date <= period.End.Date)
            {
                throw new InvalidOperationException(
                    $"This budget can only be finalized after the period closes on {period.End:dd MMM yyyy}.");
            }

            if (await GetAllocatedBudgetAmountAsync(budget.Id, budget.FromMonth, null, ct) > budget.Amount)
            {
                throw new InvalidOperationException("The planned spending exceeds the budget amount. Adjust the budget items before finalizing.");
            }

            budget.IsFinalized = true;
            budget.FinalizedAtUtc = DateTime.UtcNow;
            await _budgetsDb.SaveChangesAsync(ct);

            await _messageQueuePublisher.PublishAsync(
                _budgetFinalizationQueueOptions.QueueName,
                new BudgetFinalizationWorkItem(
                    budget.UserId,
                    budget.Id,
                    BudgetFinalizationWorkType.DocumentDelivery),
                CancellationToken.None);
            await _messageQueuePublisher.PublishAsync(
                _budgetFinalizationQueueOptions.QueueName,
                new BudgetFinalizationWorkItem(
                    budget.UserId,
                    budget.Id,
                    BudgetFinalizationWorkType.Notification),
                CancellationToken.None);

            return (await MapBudgetsAsync([budget], ct)).Single();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetRuleOptions>> GetRuleOptionsAsync(CancellationToken ct = default)
        {
            var capitecTransactions = await _capitecBankService.GetTransactionsAsync(new CapitecBankTransactionFilter(), ct);
            var discoveryTransactions = await _discoveryBankService.GetTransactionsAsync(new DiscoveryBankTransactionFilter(), ct);
            var capitecCategories = await _capitecBankService.GetTransactionCategoriesAsync(ct);
            var discoveryCategories = await _discoveryBankService.GetTransactionCategoriesAsync(ct);

            return
            [
                new BudgetRuleOptions(
                    FinancialProviders.CapitecName,
                    capitecCategories
                        .Concat(capitecTransactions.Select(transaction => transaction.Classification))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(category => category)
                        .ToList(),
                    capitecTransactions
                        .Select(transaction => transaction.Description)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(description => description)
                        .ToList(),
                    BuildDescriptionGroups(
                        capitecTransactions.Select(transaction => new TransactionRuleOptionSource(
                            transaction.Classification,
                            transaction.Description)))),
                new BudgetRuleOptions(
                    FinancialProviders.DiscoveryName,
                    discoveryCategories
                        .Concat(discoveryTransactions.Select(transaction => transaction.Type))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(category => category)
                        .ToList(),
                    discoveryTransactions
                        .Select(transaction => transaction.Details)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(description => description)
                        .ToList(),
                    BuildDescriptionGroups(
                        discoveryTransactions.Select(transaction => new TransactionRuleOptionSource(
                            transaction.Type,
                            transaction.Details))))
            ];
        }

        /// <inheritdoc />
        public async Task<BudgetItem> CreateBudgetItemAsync(CreateBudgetItemRequest request, CancellationToken ct = default)
        {
            ValidateBudget(
                request.Name,
                request.Amount,
                request.BudgetId,
                request.BudgetMonth,
                request.FromDate,
                request.ToDate,
                request.TransactionCategoryId,
                request.Rules,
                request.ComponentBudgetItemIds,
                request.ExcludedComponentBudgetItemIds);
            await using var transaction = await _budgetsDb.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, ct);
            var category = await GetBudgetCategoryAsync(request.TransactionCategoryId, ct);
            var selectedBudget = await GetValidatedBudgetAsync(
                request.BudgetId,
                request.BudgetMonth,
                request.Amount,
                request.FromDate,
                request.ToDate,
                null,
                ct);
            EnsureBudgetPeriodCanBeModified(selectedBudget);
            var components = await GetValidatedComponentsAsync(
                request.ComponentBudgetItemIds,
                request.ExcludedComponentBudgetItemIds,
                request.Amount,
                request.BudgetId,
                request.BudgetMonth,
                request.FromDate,
                request.ToDate,
                null,
                ct);
            var proposedRules = BuildEffectiveRulesForRequest(category, request.Rules);
            var proposedTransactions = await GetProposedMatchingTransactionsAsync(
                category?.Id,
                request.Rules,
                components,
                request.FromDate,
                request.ToDate,
                ct);
            await EnsureBudgetDoesNotOverlapExistingBudgetsAsync(
                request.Name,
                proposedRules,
                category?.Name,
                proposedTransactions,
                request.BudgetId,
                request.BudgetMonth,
                request.FromDate,
                request.ToDate,
                null,
                BudgetOverlapValidationContext.BudgetChange,
                ct);

            var budget = new BudgetItemEntity
            {
                UserId = _currentUser.UserId,
                Name = request.Name.Trim(),
                Icon = NormalizeBudgetIcon(request.Icon),
                Amount = request.Amount,
                IsRecurring = request.IsRecurring,
                IsMinimumAmount = request.IsMinimumAmount,
                BudgetId = selectedBudget.Id,
                Budget = selectedBudget,
                BudgetMonth = AsUtcMonth(request.BudgetMonth),
                FromDate = AsUtcDate(request.FromDate),
                ToDate = AsUtcDate(request.ToDate),
                TransactionCategoryId = category?.Id,
                TransactionCategoryName = category?.Name,
                CreatedAtUtc = DateTime.UtcNow
            };

            foreach (var rule in request.Rules.Select(ToRuleEntity))
            {
                rule.UserId = _currentUser.UserId;
                budget.Rules.Add(rule);
            }

            foreach (var childBudget in components)
            {
                budget.Components.Add(new BudgetComponentEntity
                {
                    UserId = _currentUser.UserId,
                    ChildBudgetItemId = childBudget.BudgetItem.Id,
                    ChildBudgetItem = childBudget.BudgetItem,
                    IsExcluded = childBudget.IsExcluded
                });
            }

            _budgetsDb.BudgetItems.Add(budget);
            await _budgetsDb.SaveChangesAsync(ct);
            if (await GetAllocatedBudgetAmountAsync(selectedBudget.Id, request.BudgetMonth, null, ct) > selectedBudget.Amount)
            {
                throw new InvalidOperationException("The planned spending exceeds the budget amount. Adjust the budget items before saving.");
            }
            await transaction.CommitAsync(ct);

            return (await MapBudgetItemsAsync(new[] { budget }, ct)).Single();
        }

        /// <inheritdoc />
        public async Task<BudgetItem> UpdateBudgetItemAsync(int id, UpdateBudgetItemRequest request, CancellationToken ct = default)
        {
            ValidateBudget(
                request.Name,
                request.Amount,
                request.BudgetId,
                request.BudgetMonth,
                request.FromDate,
                request.ToDate,
                request.TransactionCategoryId,
                request.Rules,
                request.ComponentBudgetItemIds,
                request.ExcludedComponentBudgetItemIds);
            await using var transaction = await _budgetsDb.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, ct);
            var category = await GetBudgetCategoryAsync(request.TransactionCategoryId, ct);
            var selectedBudget = await GetValidatedBudgetAsync(
                request.BudgetId,
                request.BudgetMonth,
                request.Amount,
                request.FromDate,
                request.ToDate,
                id,
                ct);
            EnsureBudgetPeriodCanBeModified(selectedBudget);
            var components = await GetValidatedComponentsAsync(
                request.ComponentBudgetItemIds,
                request.ExcludedComponentBudgetItemIds,
                request.Amount,
                request.BudgetId,
                request.BudgetMonth,
                request.FromDate,
                request.ToDate,
                id,
                ct);
            var proposedRules = BuildEffectiveRulesForRequest(category, request.Rules);
            var proposedTransactions = await GetProposedMatchingTransactionsAsync(
                category?.Id,
                request.Rules,
                components,
                request.FromDate,
                request.ToDate,
                ct);
            await EnsureBudgetDoesNotOverlapExistingBudgetsAsync(
                request.Name,
                proposedRules,
                category?.Name,
                proposedTransactions,
                request.BudgetId,
                request.BudgetMonth,
                request.FromDate,
                request.ToDate,
                id,
                BudgetOverlapValidationContext.BudgetChange,
                ct);

            var budget = await _budgetsDb.BudgetItems
                .Include(budgetItem => budgetItem.Budget)
                .Include(budgetItem => budgetItem.Rules)
                .Include(budgetItem => budgetItem.Components)
                    .ThenInclude(component => component.ChildBudgetItem)
                .Include(budgetItem => budgetItem.ParentComponents)
                    .ThenInclude(component => component.ParentBudgetItem)
                .FirstOrDefaultAsync(budgetItem => budgetItem.Id == id && budgetItem.UserId == _currentUser.UserId, ct);

            if (budget == null)
            {
                throw new InvalidOperationException("Budget item not found.");
            }

            if (budget.IsSystemGenerated)
            {
                throw new InvalidOperationException("This budget item is managed by ZakaInsights and cannot be changed.");
            }

            if (budget.Budget != null)
            {
                EnsureBudgetPeriodCanBeModified(budget.Budget);
            }

            budget.Name = request.Name.Trim();
            budget.Icon = NormalizeBudgetIcon(request.Icon);
            budget.Amount = request.Amount;
            budget.IsRecurring = request.IsRecurring;
            budget.IsMinimumAmount = request.IsMinimumAmount;
            budget.BudgetId = selectedBudget.Id;
            budget.Budget = selectedBudget;
            budget.BudgetMonth = AsUtcMonth(request.BudgetMonth);
            budget.FromDate = AsUtcDate(request.FromDate);
            budget.ToDate = AsUtcDate(request.ToDate);
            budget.TransactionCategoryId = category?.Id;
            budget.TransactionCategoryName = category?.Name;

            await EnsureComponentUpdateFitsParentAsync(
                budget,
                request.Amount,
                request.BudgetId,
                request.BudgetMonth,
                request.FromDate,
                request.ToDate,
                ct);

            _budgetsDb.BudgetRules.RemoveRange(budget.Rules);
            budget.Rules.Clear();

            foreach (var rule in request.Rules.Select(ToRuleEntity))
            {
                rule.UserId = _currentUser.UserId;
                budget.Rules.Add(rule);
            }

            SyncBudgetComponents(budget, components);

            await _budgetsDb.SaveChangesAsync(ct);
            if (await GetAllocatedBudgetAmountAsync(selectedBudget.Id, request.BudgetMonth, null, ct) > selectedBudget.Amount)
            {
                throw new InvalidOperationException("The planned spending exceeds the budget amount. Adjust the budget items before saving.");
            }
            await transaction.CommitAsync(ct);

            return (await MapBudgetItemsAsync(new[] { budget }, ct)).Single();
        }

        private void SyncBudgetComponents(
            BudgetItemEntity budget,
            IReadOnlyCollection<ValidatedBudgetComponent> childBudgets)
        {
            var selectedChildIds = childBudgets
                .Select(childBudget => childBudget.BudgetItem.Id)
                .ToHashSet();

            var removedComponents = budget.Components
                .Where(component => !selectedChildIds.Contains(component.ChildBudgetItemId))
                .ToList();

            foreach (var component in removedComponents)
            {
                budget.Components.Remove(component);
                _budgetsDb.BudgetComponents.Remove(component);
            }

            var existingChildIds = budget.Components
                .Select(component => component.ChildBudgetItemId)
                .ToHashSet();

            foreach (var childBudget in childBudgets.Where(childBudget => !existingChildIds.Contains(childBudget.BudgetItem.Id)))
            {
                budget.Components.Add(new BudgetComponentEntity
                {
                    UserId = _currentUser.UserId,
                    ChildBudgetItemId = childBudget.BudgetItem.Id,
                    ChildBudgetItem = childBudget.BudgetItem,
                    IsExcluded = childBudget.IsExcluded
                });
            }

            foreach (var component in budget.Components)
            {
                var matchingComponent = childBudgets.FirstOrDefault(childBudget => childBudget.BudgetItem.Id == component.ChildBudgetItemId);
                if (matchingComponent != null)
                {
                    component.IsExcluded = matchingComponent.IsExcluded;
                }
            }
        }

        /// <inheritdoc />
        public async Task DeleteBudgetItemAsync(int id, CancellationToken ct = default)
        {
            var budget = await _budgetsDb.BudgetItems
                .Include(budgetItem => budgetItem.Budget)
                .FirstOrDefaultAsync(budgetItem => budgetItem.Id == id && budgetItem.UserId == _currentUser.UserId, ct);

            if (budget == null)
            {
                return;
            }

            if (budget.IsSystemGenerated)
            {
                throw new InvalidOperationException("This budget item is managed by ZakaInsights and cannot be removed.");
            }

            if (budget.Budget != null)
            {
                EnsureBudgetPeriodCanBeModified(budget.Budget);
            }

            var isComponent = await _budgetsDb.BudgetComponents
                .AsNoTracking()
                .AnyAsync(component => component.ChildBudgetItemId == budget.Id, ct);
            if (isComponent)
            {
                throw new InvalidOperationException("This budget item is used by another budget item and cannot be removed.");
            }

            _budgetsDb.BudgetItems.Remove(budget);
            await _budgetsDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<BudgetTransaction>> GetBudgetItemTransactionsAsync(int id, CancellationToken ct = default)
        {
            return GetBudgetItemTransactionsAsync(id, includeLedgerTransaction: false, ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetTransaction>> GetBudgetItemTransactionsAsync(
            int id,
            bool includeLedgerTransaction,
            CancellationToken ct = default)
        {
            var budget = await _budgetsDb.BudgetItems
                .AsNoTracking()
                .Include(budgetItem => budgetItem.Rules)
                .Include(budgetItem => budgetItem.Components)
                    .ThenInclude(component => component.ChildBudgetItem)
                .FirstOrDefaultAsync(budgetItem => budgetItem.Id == id && budgetItem.UserId == _currentUser.UserId, ct);

            if (budget == null)
            {
                throw new InvalidOperationException("Budget item not found.");
            }

            // Keep ledger metadata separate until matching is complete. Budget allocation
            // still compares the same seven display/accounting fields, not the extra record.
            var ledger = includeLedgerTransaction
                ? new Dictionary<BudgetTransaction, ZInTransaction>(ReferenceEqualityComparer.Instance)
                : null;
            var transactions = await GetMatchingTransactionsAsync(budget, ct, ledger);
            if (ledger is null)
            {
                return transactions;
            }

            return transactions
                .Select(transaction => ledger.TryGetValue(transaction, out var record)
                    ? transaction with { LedgerTransaction = record }
                    : transaction)
                .ToList();
        }

        /// <inheritdoc />
        public async Task EnsureCategoryBudgetItemsRemainValidAsync(int categoryId, CancellationToken ct = default)
        {
            var affectedCategoryIds = await GetBudgetCategoryIdsAffectedByCategoryAsync(categoryId, ct);
            if (affectedCategoryIds.Count == 0)
            {
                return;
            }

            var budgets = await _budgetsDb.BudgetItems
                .AsNoTracking()
                .Include(budgetItem => budgetItem.Rules)
                .Include(budgetItem => budgetItem.Components)
                    .ThenInclude(component => component.ChildBudgetItem)
                .Where(budgetItem => budgetItem.UserId == _currentUser.UserId)
                .Where(budgetItem => !budgetItem.IsSystemGenerated)
                .Where(budgetItem => budgetItem.BudgetId.HasValue && budgetItem.BudgetMonth.HasValue)
                .Where(budgetItem => budgetItem.TransactionCategoryId.HasValue &&
                    affectedCategoryIds.Contains(budgetItem.TransactionCategoryId.Value))
                .ToListAsync(ct);

            foreach (var budget in budgets)
            {
                await EnsureBudgetDoesNotOverlapExistingBudgetsAsync(
                    budget.Name,
                    await GetEffectiveRulesAsync(budget, ct),
                    await GetBudgetCategoryNameAsync(budget.TransactionCategoryId, ct) ??
                        budget.TransactionCategoryName,
                    await GetMatchingTransactionsAsync(budget, ct),
                    budget.BudgetId!.Value,
                    budget.BudgetMonth!.Value,
                    budget.FromDate,
                    budget.ToDate,
                    budget.Id,
                    BudgetOverlapValidationContext.CategoryUpdate,
                    ct);
            }
        }

        /// <inheritdoc />
        public async Task DeleteUserDataAsync(string userId, CancellationToken ct = default)
        {
            _logger.LogInformation("Deleting budget data for {UserId}.", userId);

            if (Transaction.Current != null)
            {
                await DeleteUserDataCoreAsync(userId, ct);
                return;
            }

            await using var transaction = await _budgetsDb.Database.BeginTransactionAsync(ct);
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
            await _budgetsDb.BudgetItems
                .Where(budgetItem => budgetItem.UserId == userId)
                .ExecuteDeleteAsync(ct);

            await _budgetsDb.Budgets
                .Where(budgetPeriod => budgetPeriod.UserId == userId)
                .ExecuteDeleteAsync(ct);
        }

        private async Task<IReadOnlyList<BudgetItem>> MapBudgetItemsAsync(
            IReadOnlyCollection<BudgetItemEntity> budgets,
            CancellationToken ct)
        {
            var result = new List<BudgetItem>(budgets.Count);
            var allocations = new Dictionary<(int BudgetId, DateTime Month), (decimal Total, Dictionary<int, decimal> Items)>();
            var spentAmounts = new Dictionary<int, decimal>();
            var matchedTransactions = new Dictionary<int, IReadOnlyList<BudgetTransaction>>();

            foreach (var budget in budgets)
            {
                if (!matchedTransactions.TryGetValue(budget.Id, out var transactions))
                {
                    transactions = await GetMatchingTransactionsAsync(budget, ct);
                    matchedTransactions.Add(budget.Id, transactions);
                }
                var components = await MapComponentsAsync(budget, ct);
                var spent = transactions.Sum(transaction => transaction.Amount);
                spentAmounts[budget.Id] = spent;
                var allocatedAmount = 0m;
                if (budget.BudgetId.HasValue && budget.BudgetMonth.HasValue)
                {
                    var key = (BudgetId: budget.BudgetId.Value, Month: AsUtcMonth(budget.BudgetMonth.Value));
                    if (!allocations.TryGetValue(key, out var allocation))
                    {
                        var items = await ReadAllocatedBudgetAmountsAsync(key.BudgetId, key.Month, ct);
                        allocation = (items.Values.Sum(), items);
                        allocations.Add(key, allocation);
                    }

                    allocatedAmount = allocation.Total - allocation.Items.GetValueOrDefault(budget.Id);
                }
                var budgetAmount = budget.Amount;
                var parentComponent = budget.ParentComponents.FirstOrDefault(component => !component.IsExcluded);
                var parentBudget = parentComponent?.ParentBudgetItem;
                decimal? parentSpent = null;
                if (parentBudget != null)
                {
                    if (!spentAmounts.TryGetValue(parentBudget.Id, out var parentTotal))
                    {
                        var parentTransactions = await GetBudgetMatchingTransactionsAsync(parentBudget.Id, budget.UserId, ct);
                        parentTotal = parentTransactions.Sum(transaction => transaction.Amount);
                        spentAmounts.Add(parentBudget.Id, parentTotal);
                        matchedTransactions.TryAdd(parentBudget.Id, parentTransactions);
                    }

                    parentSpent = parentTotal;
                }

                result.Add(_mapper.Map<BudgetItem>(new BudgetItemMappingSource(
                    budget,
                    budget.IsSystemGenerated ? GetSystemBudgetName(budget) : budget.Name,
                    budgetAmount,
                    budget.ParentComponents.Any(component => !component.IsExcluded),
                    parentComponent?.ParentBudgetItemId,
                    parentComponent?.ParentBudgetItem?.Name,
                    parentBudget?.Amount,
                    parentSpent,
                    budget.BudgetId.HasValue && budget.BudgetMonth.HasValue
                        ? allocatedAmount + budgetAmount
                        : null,
                    budget.BudgetId.HasValue && budget.BudgetMonth.HasValue && budget.Budget != null
                        ? budget.Budget.Amount - allocatedAmount - budgetAmount
                        : null,
                    spent,
                    transactions.Count,
                    budget.Rules
                        .OrderBy(rule => rule.Provider)
                        .ThenBy(rule => rule.Category)
                        .ThenBy(rule => rule.DescriptionValue)
                        .Select(_mapper.Map<BudgetRule>)
                        .ToList(),
                    components)));
            }

            return result;
        }

        private async Task<IReadOnlyList<BudgetTransaction>> GetBudgetMatchingTransactionsAsync(
            int budgetId,
            string userId,
            CancellationToken ct)
        {
            var budget = await _budgetsDb.BudgetItems
                .AsNoTracking()
                .Include(item => item.Rules)
                .Include(item => item.Components)
                    .ThenInclude(component => component.ChildBudgetItem)
                .FirstOrDefaultAsync(
                    budgetItem => budgetItem.Id == budgetId &&
                        budgetItem.UserId == userId,
                    ct);

            if (budget == null)
            {
                return [];
            }

            return await GetMatchingTransactionsAsync(budget, ct);
        }

        private async Task<IReadOnlyList<BudgetTransaction>> GetMatchingTransactionsAsync(
            BudgetItemEntity budget,
            CancellationToken ct,
            Dictionary<BudgetTransaction, ZInTransaction>? ledger = null)
        {
            var rules = GetDirectRules(budget);
            if (budget.IsSystemGenerated)
            {
                return IsIncomeSystemBudget(budget)
                    ? await GetUnallocatedIncomeTransactionsAsync(budget, ct, ledger)
                    : await GetUnbudgetedTransactionsAsync(budget, ct, ledger);
            }

            if (budget.Components.Count > 0)
            {
                var transactions = new HashSet<BudgetTransaction>();
                foreach (var component in budget.Components)
                {
                    var childBudget = component.ChildBudgetItem ?? await _budgetsDb.BudgetItems
                        .AsNoTracking()
                        .Include(budgetItem => budgetItem.Components)
                            .ThenInclude(childComponent => childComponent.ChildBudgetItem)
                        .FirstOrDefaultAsync(
                            child => child.Id == component.ChildBudgetItemId &&
                                child.UserId == budget.UserId,
                            ct);

                    if (childBudget == null)
                    {
                        continue;
                    }

                    if (childBudget.UserId != budget.UserId)
                    {
                        continue;
                    }

                    childBudget.Rules = await _budgetsDb.BudgetRules
                        .AsNoTracking()
                        .Where(rule => rule.BudgetItemId == childBudget.Id)
                        .ToListAsync(ct);

                    var componentTransactions = await GetMatchingTransactionsAsync(childBudget, ct, component.IsExcluded ? null : ledger);
                    if (component.IsExcluded)
                    {
                        continue;
                    }

                    foreach (var transaction in componentTransactions)
                    {
                        transactions.Add(transaction);
                    }
                }

                if (budget.TransactionCategoryId.HasValue || rules.Count > 0)
                {
                    foreach (var transaction in await GetTransactionsForBudgetSourcesAsync(budget, rules, ct, ledger))
                    {
                        transactions.Add(transaction);
                    }
                }

                foreach (var component in budget.Components.Where(component => component.IsExcluded))
                {
                    var childBudget = component.ChildBudgetItem ?? await _budgetsDb.BudgetItems
                        .AsNoTracking()
                        .Include(budgetItem => budgetItem.Components)
                            .ThenInclude(childComponent => childComponent.ChildBudgetItem)
                        .FirstOrDefaultAsync(
                            child => child.Id == component.ChildBudgetItemId &&
                                child.UserId == budget.UserId,
                            ct);

                    if (childBudget == null || childBudget.UserId != budget.UserId)
                    {
                        continue;
                    }

                    childBudget.Rules = await _budgetsDb.BudgetRules
                        .AsNoTracking()
                        .Where(rule => rule.BudgetItemId == childBudget.Id)
                        .ToListAsync(ct);

                    foreach (var transaction in await GetMatchingTransactionsAsync(childBudget, ct))
                    {
                        transactions.Remove(transaction);
                    }
                }

                return transactions
                    .OrderByDescending(transaction => transaction.Date)
                    .ThenBy(transaction => transaction.Description)
                    .ToList();
            }

            if (!budget.TransactionCategoryId.HasValue && rules.Count == 0)
            {
                return [];
            }

            return await GetTransactionsForBudgetSourcesAsync(budget, rules, ct, ledger);
        }

        private async Task<IReadOnlyList<BudgetTransaction>> GetProposedMatchingTransactionsAsync(
            int? transactionCategoryId,
            IReadOnlyList<CreateBudgetRuleRequest> rules,
            IReadOnlyCollection<ValidatedBudgetComponent> components,
            DateTime? fromDate,
            DateTime? toDate,
            CancellationToken ct)
        {
            var budget = new BudgetItemEntity
            {
                UserId = _currentUser.UserId,
                TransactionCategoryId = transactionCategoryId,
                FromDate = AsUtcDate(fromDate),
                ToDate = AsUtcDate(toDate)
            };

            foreach (var rule in rules.Select(ToRuleEntity))
            {
                rule.UserId = _currentUser.UserId;
                budget.Rules.Add(rule);
            }

            foreach (var component in components)
            {
                budget.Components.Add(new BudgetComponentEntity
                {
                    UserId = _currentUser.UserId,
                    ChildBudgetItemId = component.BudgetItem.Id,
                    ChildBudgetItem = component.BudgetItem,
                    IsExcluded = component.IsExcluded
                });
            }

            return await GetMatchingTransactionsAsync(budget, ct);
        }

        private async Task<IReadOnlyList<BudgetTransaction>> GetTransactionsForBudgetSourcesAsync(
            BudgetItemEntity budget,
            IReadOnlyList<BudgetRuleEntity> directRules,
            CancellationToken ct,
            Dictionary<BudgetTransaction, ZInTransaction>? ledger = null)
        {
            if (!budget.TransactionCategoryId.HasValue)
            {
                return await GetTransactionsForRulesAsync(
                    directRules,
                    budget.FromDate,
                    budget.ToDate,
                    ct,
                    ledger);
            }

            var transactions = new HashSet<BudgetTransaction>();
            foreach (var transaction in await GetTransactionsForCategoryAsync(
                budget.TransactionCategoryId.Value,
                budget.FromDate,
                budget.ToDate,
                ct,
                ledger))
            {
                transactions.Add(transaction);
            }

            var inclusionRules = directRules
                .Where(rule => !IsExclusionRule(rule))
                .ToList();

            if (inclusionRules.Count > 0)
            {
                foreach (var transaction in await GetTransactionsForRulesAsync(
                    directRules,
                    budget.FromDate,
                    budget.ToDate,
                    ct,
                    ledger))
                {
                    transactions.Add(transaction);
                }
            }

            var exclusionRules = directRules
                .Where(IsExclusionRule)
                .ToList();

            if (exclusionRules.Count > 0)
            {
                transactions.RemoveWhere(transaction =>
                    exclusionRules.Any(rule => MatchesRuleExclusion(rule, transaction)));
            }

            return transactions
                .Where(transaction => !transaction.IsMoneyIn)
                .Where(transaction => transaction.Amount > 0m)
                .OrderByDescending(transaction => transaction.Date)
                .ThenBy(transaction => transaction.Description)
                .ToList();
        }

        private async Task<IReadOnlyList<BudgetTransaction>> GetTransactionsForCategoryAsync(
            int categoryId,
            DateTime? fromDate,
            DateTime? toDate,
            CancellationToken ct,
            Dictionary<BudgetTransaction, ZInTransaction>? ledger = null)
        {
            var result = await _transactionCategorizationService.QueryTransactionsAsync(
                categoryId,
                new ZInTransactionFilter
                {
                    FromDate = fromDate,
                    ToDate = toDate
                },
                ct);

            return BuildReportableCategoryBudgetTransactions(result.Transactions, ledger);
        }

        private static IReadOnlyList<BudgetTransaction> BuildReportableCategoryBudgetTransactions(
            IEnumerable<ZInTransaction> transactions,
            Dictionary<BudgetTransaction, ZInTransaction>? ledger)
        {
            return transactions
                .Where(transaction => transaction.IsReportable)
                .Select(transaction => CollectLedgerRecord(
                    new BudgetTransaction(
                        transaction.Provider,
                        transaction.Date,
                        transaction.Description,
                        transaction.Category,
                        Math.Abs(transaction.MoneyOut ?? 0m) + Math.Abs(transaction.Fee ?? 0m),
                        transaction.AccountNumber,
                        false,
                        transaction.NameOverride),
                    ledger,
                    () => transaction))
                .Where(transaction => transaction.Amount > 0m)
                .ToList();
        }

        private async Task<IReadOnlyList<BudgetTransaction>> GetTransactionsForRulesAsync(
            IReadOnlyList<BudgetRuleEntity> rules,
            DateTime? fromDate,
            DateTime? toDate,
            CancellationToken ct,
            Dictionary<BudgetTransaction, ZInTransaction>? ledger = null)
        {
            var transactions = new List<BudgetTransaction>();

            if (ShouldIncludeProvider(rules, FinancialProviders.CapitecName))
            {
                var capitecTransactions = await _capitecBankService.GetTransactionsAsync(
                    new CapitecBankTransactionFilter
                    {
                        FromDate = fromDate,
                        ToDate = toDate
                    },
                    ct);

                transactions.AddRange(BudgetTransactionQueryProcessor
                    .ExcludeSplitParents(capitecTransactions)
                    .Select(transaction => CollectLedgerRecord(
                        new BudgetTransaction(
                            FinancialProviders.CapitecName,
                            transaction.Date,
                            transaction.Description,
                            transaction.Classification,
                            Math.Abs(transaction.MoneyOut ?? 0m) + Math.Abs(transaction.Fee ?? 0m),
                            null,
                            false,
                            transaction.NameOverride),
                        ledger,
                        () => _mapper.Map<ZInTransaction>(transaction))));
            }

            if (ShouldIncludeProvider(rules, FinancialProviders.DiscoveryName))
            {
                var discoveryTransactions = await _discoveryBankService.GetTransactionsAsync(
                    new DiscoveryBankTransactionFilter
                    {
                        FromDate = fromDate,
                        ToDate = toDate,
                        IsCredit = false
                    },
                    ct);

                transactions.AddRange(BudgetTransactionQueryProcessor
                    .ExcludeSplitParents(discoveryTransactions)
                    .Select(transaction => CollectLedgerRecord(
                        new BudgetTransaction(
                            FinancialProviders.DiscoveryName,
                            transaction.Date,
                            transaction.Details,
                            transaction.Type,
                            Math.Abs(transaction.Amount),
                            null,
                            false,
                            transaction.NameOverride),
                        ledger,
                        () => _mapper.Map<ZInTransaction>(transaction))));
            }

            return transactions
                .Where(transaction => MatchesAnyRule(rules, transaction))
                .Where(transaction => !transaction.IsMoneyIn)
                .Where(transaction => transaction.Amount > 0m)
                .OrderByDescending(transaction => transaction.Date)
                .ThenBy(transaction => transaction.Description)
                .ToList();
        }

        private async Task<IReadOnlyList<BudgetTransaction>> GetUnbudgetedTransactionsAsync(
            BudgetItemEntity budget,
            CancellationToken ct,
            Dictionary<BudgetTransaction, ZInTransaction>? ledger = null)
        {
            var allTransactions = await GetUnallocatedCandidateTransactionsAsync(
                budget.FromDate,
                budget.ToDate,
                includeMoneyIn: false,
                ct,
                ledger);

            var allocatedTransactions = new HashSet<BudgetTransactionAllocationKey>();
            if (budget.BudgetId.HasValue && budget.BudgetMonth.HasValue)
            {
                var siblingBudgets = await _budgetsDb.BudgetItems
                    .AsNoTracking()
                    .Include(item => item.Rules)
                    .Include(item => item.Components)
                        .ThenInclude(component => component.ChildBudgetItem)
                    .Where(item => item.UserId == budget.UserId)
                    .Where(item => item.BudgetId == budget.BudgetId)
                    .Where(item => item.BudgetMonth == budget.BudgetMonth)
                    .Where(item => !item.IsSystemGenerated)
                    .ToListAsync(ct);

                foreach (var sibling in siblingBudgets)
                {
                    foreach (var transaction in await GetMatchingTransactionsAsync(sibling, ct))
                    {
                        allocatedTransactions.Add(BudgetTransactionAllocationKey.From(transaction));
                    }
                }
            }

            return allTransactions
                .Where(transaction => !allocatedTransactions.Contains(BudgetTransactionAllocationKey.From(transaction)))
                .OrderByDescending(transaction => transaction.Date)
                .ThenBy(transaction => transaction.Description)
                .ToList();
        }

        private async Task<IReadOnlyList<BudgetTransaction>> GetUnallocatedIncomeTransactionsAsync(
            BudgetItemEntity budget,
            CancellationToken ct,
            Dictionary<BudgetTransaction, ZInTransaction>? ledger = null)
        {
            var transactions = await GetUnallocatedCandidateTransactionsAsync(
                budget.FromDate,
                budget.ToDate,
                includeMoneyIn: true,
                ct,
                ledger);

            return transactions
                .Where(transaction => !string.Equals(
                    transaction.Category?.Trim(),
                    SalaryCategoryName,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        private async Task<IReadOnlyList<BudgetTransaction>> GetUnallocatedCandidateTransactionsAsync(
            DateTime? fromDate,
            DateTime? toDate,
            bool includeMoneyIn,
            CancellationToken ct,
            Dictionary<BudgetTransaction, ZInTransaction>? ledger = null)
        {
            var transactions = new List<BudgetTransaction>();
            var internalTransferMatchingEnabled = await _userSettingsService
                .IsInternalTransferMatchingEnabledAsync(ct);
            var crossBankTransferMatchingEnabled = await _userSettingsService
                .IsCrossBankTransferMatchingEnabledAsync(ct);

            var capitecTransactions = await _capitecBankService.GetTransactionsAsync(
                new CapitecBankTransactionFilter
                {
                    FromDate = fromDate,
                    ToDate = toDate,
                    IncludeSplitParents = true
                },
                ct);

            var capitecBudgetTransactions = BudgetTransactionQueryProcessor
                .ExcludeSplitParents(capitecTransactions)
                .Select(transaction => new BudgetTransactionCandidate(
                    CollectLedgerRecord(
                        new BudgetTransaction(
                            FinancialProviders.CapitecName,
                            transaction.Date,
                            transaction.Description,
                            transaction.Classification,
                            Math.Abs(transaction.MoneyIn ?? transaction.MoneyOut ?? 0m) + Math.Abs(transaction.Fee ?? 0m),
                            transaction.AccountNumber,
                            transaction.MoneyIn.HasValue && transaction.MoneyIn.Value != 0m,
                            transaction.NameOverride),
                        ledger,
                        () => _mapper.Map<ZInTransaction>(transaction)),
                    new ZInTransaction(
                        FinancialProviders.CapitecName,
                        transaction.Id,
                        transaction.AccountNumber,
                        transaction.Date,
                        transaction.Description,
                        transaction.OriginalDescription,
                        transaction.DescriptionOverride,
                        transaction.Classification,
                        transaction.OriginalClassification,
                        transaction.ClassificationOverride,
                        transaction.MoneyIn,
                        Absolute(transaction.MoneyOut),
                        Absolute(transaction.Fee),
                        transaction.Balance,
                        null,
                        null)))
                .ToList();

            var matchedCapitecIndexes = internalTransferMatchingEnabled
                ? CapitecInternalTransferMatcher.FindMatchedIndexes(
                    capitecBudgetTransactions
                        .Select((transaction, index) => new CapitecInternalTransferCandidate(
                            index,
                            transaction.BudgetTransaction.AccountNumber ?? string.Empty,
                            transaction.BudgetTransaction.Date,
                            transaction.BudgetTransaction.Description,
                            GetTransferMatchAmount(transaction.QueryTransaction),
                            transaction.BudgetTransaction.IsMoneyIn))
                        .ToList())
                : new HashSet<int>();

            var remainingCapitecTransactions = capitecBudgetTransactions
                .Where((_, index) => !matchedCapitecIndexes.Contains(index))
                .ToList();

            var discoveryTransactions = await _discoveryBankService.GetTransactionsAsync(
                new DiscoveryBankTransactionFilter
                {
                    FromDate = fromDate,
                    ToDate = toDate,
                    IncludeSplitParents = true
                },
                ct);

            var discoveryBudgetTransactions = BudgetTransactionQueryProcessor
                .ExcludeSplitParents(discoveryTransactions)
                .Select(transaction => new BudgetTransactionCandidate(
                    CollectLedgerRecord(
                        new BudgetTransaction(
                            FinancialProviders.DiscoveryName,
                            transaction.Date,
                            transaction.Details,
                            transaction.Type,
                            Math.Abs(transaction.Amount),
                            transaction.AccountNumber,
                            transaction.IsCredit,
                            transaction.NameOverride),
                        ledger,
                        () => _mapper.Map<ZInTransaction>(transaction)),
                    new ZInTransaction(
                        FinancialProviders.DiscoveryName,
                        transaction.Id,
                        transaction.AccountNumber,
                        transaction.Date,
                        transaction.Details,
                        transaction.OriginalDetails,
                        transaction.DetailsOverride,
                        transaction.Type,
                        transaction.OriginalType,
                        transaction.TypeOverride,
                        transaction.IsCredit ? Math.Abs(transaction.Amount) : null,
                        transaction.IsCredit ? null : Math.Abs(transaction.Amount),
                        null,
                        null,
                        null,
                        null)))
                .ToList();

            var matchedDiscoveryIndexes = internalTransferMatchingEnabled
                ? DiscoveryInternalTransferMatcher.FindMatchedIndexes(
                    discoveryBudgetTransactions
                        .Select((transaction, index) => new DiscoveryInternalTransferCandidate(
                            index,
                            transaction.BudgetTransaction.AccountNumber ?? string.Empty,
                            transaction.BudgetTransaction.Date,
                            transaction.BudgetTransaction.Description,
                            GetTransferMatchAmount(transaction.QueryTransaction),
                            transaction.BudgetTransaction.IsMoneyIn,
                            transaction.BudgetTransaction.Category))
                        .ToList())
                : new HashSet<int>();

            var remainingDiscoveryTransactions = discoveryBudgetTransactions
                .Where((_, index) => !matchedDiscoveryIndexes.Contains(index))
                .ToList();

            var crossBankCandidates = remainingCapitecTransactions
                .Concat(remainingDiscoveryTransactions)
                .ToList();

            var transferRules = await _transferRuleService.GetAsync(ct);
            var matchedUserRuleIndexes = UserTransferRuleMatcher.FindMatchedIndexes(
                crossBankCandidates
                    .Select(candidate => candidate.QueryTransaction)
                    .ToList(),
                transferRules);
            var remainingUserRuleCandidates = crossBankCandidates
                .Where((_, index) => !matchedUserRuleIndexes.Contains(index))
                .ToList();

            var matchedCrossBankIndexes = crossBankTransferMatchingEnabled
                ? CrossBankTransferMatcher.FindMatchedIndexes(
                    remainingUserRuleCandidates
                        .Select(candidate => candidate.QueryTransaction)
                        .ToList())
                : new HashSet<int>();

            transactions.AddRange(remainingUserRuleCandidates
                .Where((_, index) => !matchedCrossBankIndexes.Contains(index))
                .Select(candidate => candidate.BudgetTransaction)
                .Where(transaction => transaction.IsMoneyIn == includeMoneyIn));

            return transactions
                .Where(transaction => transaction.Amount > 0m)
                .OrderByDescending(transaction => transaction.Date)
                .ThenBy(transaction => transaction.Description)
                .ToList();
        }

        private static BudgetTransaction CollectLedgerRecord(
            BudgetTransaction row,
            Dictionary<BudgetTransaction, ZInTransaction>? ledger,
            Func<ZInTransaction> resolveRecord)
        {
            if (ledger is not null)
            {
                ledger.Add(row, resolveRecord());
            }

            return row;
        }

        private async Task<IReadOnlyList<BudgetRuleEntity>> GetEffectiveRulesAsync(
            BudgetItemEntity budget,
            CancellationToken ct)
        {
            var rules = budget.Rules
                .Select(rule => new BudgetRuleEntity
                {
                    Id = rule.Id,
                    UserId = rule.UserId,
                    BudgetItemId = rule.BudgetItemId,
                    Provider = rule.Provider,
                    Category = rule.Category,
                    DescriptionValue = rule.DescriptionValue,
                    DescriptionMatchType = rule.DescriptionMatchType,
                    IsExcluded = rule.IsExcluded,
                    Name = rule.Name
                })
                .ToList();

            if (budget.TransactionCategoryId.HasValue)
            {
                var categoryRules = await _transactionCategorizationService.GetEffectiveRulesAsync(
                    budget.TransactionCategoryId.Value,
                    ct);

                rules.AddRange(categoryRules.Select(rule => new BudgetRuleEntity
                {
                    Id = rule.Id,
                    UserId = budget.UserId,
                    Provider = rule.Provider,
                    Category = rule.Category,
                    DescriptionValue = rule.DescriptionValue,
                    DescriptionMatchType = ToEntityMatchType(rule.DescriptionMatchType),
                    IsExcluded = rule.IsExcluded,
                    Name = rule.Name
                }));
            }

            return rules
                .OrderBy(rule => rule.Provider)
                .ThenBy(rule => rule.Category)
                .ThenBy(rule => rule.DescriptionValue)
                .ToList();
        }

        private static IReadOnlyList<BudgetRuleEntity> GetDirectRules(BudgetItemEntity budget)
        {
            return budget.Rules
                .Select(rule => new BudgetRuleEntity
                {
                    Id = rule.Id,
                    UserId = rule.UserId,
                    BudgetItemId = rule.BudgetItemId,
                    Provider = rule.Provider,
                    Category = rule.Category,
                    DescriptionValue = rule.DescriptionValue,
                    DescriptionMatchType = rule.DescriptionMatchType,
                    IsExcluded = rule.IsExcluded,
                    Name = rule.Name
                })
                .OrderBy(rule => rule.Provider)
                .ThenBy(rule => rule.Category)
                .ThenBy(rule => rule.DescriptionValue)
                .ToList();
        }

        private static decimal GetTransferMatchAmount(ZInTransaction transaction)
        {
            return Math.Abs(transaction.MoneyIn ?? transaction.MoneyOut ?? 0m);
        }

        private static decimal? Absolute(decimal? value)
        {
            return value.HasValue ? Math.Abs(value.Value) : null;
        }

        private static bool ShouldIncludeProvider(IReadOnlyList<BudgetRuleEntity> rules, string provider)
        {
            return rules.Count == 0 ||
                rules.Any(rule =>
                    string.IsNullOrWhiteSpace(rule.Provider) ||
                    string.Equals(rule.Provider, provider, StringComparison.OrdinalIgnoreCase));
        }

        private static bool MatchesAnyRule(IReadOnlyList<BudgetRuleEntity> rules, BudgetTransaction transaction)
        {
            if (rules.Count == 0)
            {
                return true;
            }

            var providerRules = rules
                .Where(rule => string.IsNullOrWhiteSpace(rule.Provider) ||
                    string.Equals(rule.Provider, transaction.Provider, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (providerRules.Count == 0)
            {
                return false;
            }

            var exclusions = providerRules
                .Where(rule => rule.IsExcluded ||
                    rule.DescriptionMatchType == EntityDescriptionMatchType.NotContains)
                .ToList();

            if (exclusions.Any(rule => MatchesRuleExclusion(rule, transaction)))
            {
                return false;
            }

            var inclusions = providerRules
                .Where(rule => !rule.IsExcluded &&
                    rule.DescriptionMatchType != EntityDescriptionMatchType.NotContains)
                .ToList();

            if (inclusions.Count > 0)
            {
                return inclusions.Any(rule => MatchesRule(rule, transaction));
            }

            return exclusions.Any(rule => !rule.IsExcluded) &&
                exclusions.Any(rule => MatchesRule(rule, transaction));
        }

        private static bool IsExclusionRule(BudgetRuleEntity rule)
        {
            return rule.IsExcluded ||
                rule.DescriptionMatchType == EntityDescriptionMatchType.NotContains;
        }

        private static bool MatchesRuleExclusion(BudgetRuleEntity rule, BudgetTransaction transaction)
        {
            if (rule.IsExcluded)
            {
                return MatchesRule(rule, transaction);
            }

            return RuleCategoryMatches(rule, transaction) &&
                !string.IsNullOrWhiteSpace(rule.DescriptionValue) &&
                ContainsRulePhrase(transaction.Description, rule.DescriptionValue.Trim());
        }

        private static bool RuleCategoryMatches(BudgetRuleEntity rule, BudgetTransaction transaction)
        {
            return string.IsNullOrWhiteSpace(rule.Category) ||
                string.Equals(rule.Category, transaction.Category, StringComparison.OrdinalIgnoreCase);
        }

        private static bool MatchesRule(BudgetRuleEntity rule, BudgetTransaction transaction)
        {
            if (!string.IsNullOrWhiteSpace(rule.Provider) &&
                !string.Equals(rule.Provider, transaction.Provider, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(rule.Category) &&
                !string.Equals(rule.Category, transaction.Category, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!DescriptionMatches(rule, transaction.Description))
            {
                return false;
            }

            return true;
        }

        private static void ValidateBudget(
            string name,
            decimal amount,
            int budgetId,
            DateTime salaryMonth,
            DateTime? fromDate,
            DateTime? toDate,
            int? transactionCategoryId,
            IReadOnlyList<CreateBudgetRuleRequest> rules,
            IReadOnlyList<int> componentBudgetIds,
            IReadOnlyList<int> excludedComponentBudgetItemIds)
        {
            componentBudgetIds ??= [];
            excludedComponentBudgetItemIds ??= [];

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidOperationException("Budget item name is required.");
            }

            if (amount <= 0m)
            {
                throw new InvalidOperationException("Budget item amount must be greater than zero.");
            }

            if (budgetId <= 0)
            {
                throw new InvalidOperationException("Choose the budget month that funds this budget.");
            }

            if (salaryMonth == default)
            {
                throw new InvalidOperationException("Choose the budget month that funds this budget.");
            }

            if (!fromDate.HasValue || !toDate.HasValue)
            {
                throw new InvalidOperationException("Budget item start and end dates are required.");
            }

            if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
            {
                throw new InvalidOperationException("Budget item start date cannot be after the end date.");
            }

            if (componentBudgetIds.Intersect(excludedComponentBudgetItemIds).Any())
            {
                throw new InvalidOperationException("A budget item cannot include and exclude the same budget item.");
            }

            if (!transactionCategoryId.HasValue &&
                rules.Count == 0 &&
                componentBudgetIds.Count == 0 &&
                excludedComponentBudgetItemIds.Count == 0)
            {
                throw new InvalidOperationException("Choose a category, add at least one budget item rule, or select one or more budget items.");
            }

            if (!transactionCategoryId.HasValue && rules.Any(rule =>
                    string.IsNullOrWhiteSpace(rule.Provider) &&
                    string.IsNullOrWhiteSpace(rule.Category) &&
                    string.IsNullOrWhiteSpace(rule.DescriptionValue)))
            {
                throw new InvalidOperationException("Each budget rule must match a provider, category, or description.");
            }

            if (rules.Any(rule =>
                    !string.IsNullOrWhiteSpace(rule.DescriptionValue) &&
                    !IsValidMatchType(rule.DescriptionMatchType)))
            {
                throw new InvalidOperationException("Each budget rule with a description must have a description match type.");
            }
        }

        private static bool IsValidMatchType(KMLabs.ZakaInsights.DTOs.Rules.DescriptionMatchType? matchType)
        {
            return matchType.HasValue && Enum.IsDefined(matchType.Value) && matchType.Value != 0;
        }

        private async Task<IReadOnlyList<ValidatedBudgetComponent>> GetValidatedComponentsAsync(
            IReadOnlyList<int>? componentBudgetIds,
            IReadOnlyList<int>? excludedComponentBudgetItemIds,
            decimal parentAmount,
            int budgetId,
            DateTime salaryMonth,
            DateTime? fromDate,
            DateTime? toDate,
            int? parentBudgetId,
            CancellationToken ct)
        {
            componentBudgetIds ??= [];
            excludedComponentBudgetItemIds ??= [];

            if (componentBudgetIds.Count == 0 && excludedComponentBudgetItemIds.Count == 0)
            {
                return [];
            }

            var includedIds = componentBudgetIds
                .Distinct()
                .ToList();
            var excludedIds = excludedComponentBudgetItemIds
                .Distinct()
                .ToList();
            if (includedIds.Intersect(excludedIds).Any())
            {
                throw new InvalidOperationException("A budget item cannot include and exclude the same budget item.");
            }

            var distinctIds = includedIds
                .Concat(excludedIds)
                .Distinct()
                .ToList();
            if (parentBudgetId.HasValue && distinctIds.Contains(parentBudgetId.Value))
            {
                throw new InvalidOperationException("A budget item cannot be based on itself.");
            }

            var month = AsUtcMonth(salaryMonth);
            var components = await _budgetsDb.BudgetItems
                .AsNoTracking()
                .Include(budgetItem => budgetItem.Components)
                .Include(budgetItem => budgetItem.ParentComponents)
                .Where(budgetItem => budgetItem.UserId == _currentUser.UserId)
                .Where(budgetItem => distinctIds.Contains(budgetItem.Id))
                .ToListAsync(ct);

            if (components.Count != distinctIds.Count)
            {
                throw new InvalidOperationException("One or more selected budget items could not be found.");
            }

            if (components.Any(budgetItem => budgetItem.IsSystemGenerated))
            {
                throw new InvalidOperationException("System budget items cannot be used to build another budget item.");
            }

            if (components.Any(budgetItem => budgetItem.Components.Any(component => !component.IsExcluded)))
            {
                throw new InvalidOperationException("A budget item that is already based on other budget items cannot be used as a component.");
            }

            if (components
                .Where(budgetItem => includedIds.Contains(budgetItem.Id))
                .Any(budgetItem => budgetItem.ParentComponents
                    .Where(component => !component.IsExcluded)
                    .Any(component => !parentBudgetId.HasValue || component.ParentBudgetItemId != parentBudgetId.Value)))
            {
                throw new InvalidOperationException("One or more selected budget items already belong to another budget item.");
            }

            if (components.Any(budgetItem => budgetItem.BudgetId != budgetId || budgetItem.BudgetMonth != month))
            {
                throw new InvalidOperationException("Selected budget items must use the same budget month as the parent budget item.");
            }

            var normalizedFromDate = AsUtcDate(fromDate)!.Value;
            var normalizedToDate = AsUtcDate(toDate)!.Value;
            if (components.Any(budgetItem => budgetItem.FromDate!.Value.Date < normalizedFromDate.Date ||
                    budgetItem.ToDate!.Value.Date > normalizedToDate.Date))
            {
                throw new InvalidOperationException("Selected budget items must fall within the parent budget item's period.");
            }

            var componentTotal = components
                .Where(budgetItem => includedIds.Contains(budgetItem.Id))
                .Sum(budgetItem => budgetItem.Amount);
            if (componentTotal > parentAmount)
            {
                throw new InvalidOperationException("Selected budget items cannot exceed the parent budget item amount.");
            }

            return components
                .Select(budgetItem => new ValidatedBudgetComponent(
                    budgetItem,
                    excludedIds.Contains(budgetItem.Id)))
                .ToList();
        }

        private async Task<IReadOnlyList<BudgetComponent>> MapComponentsAsync(
            BudgetItemEntity budget,
            CancellationToken ct)
        {
            if (budget.Components.Count == 0)
            {
                return [];
            }

            var result = new List<BudgetComponent>();
            foreach (var component in budget.Components.OrderBy(component => component.ChildBudgetItem.Name))
            {
                component.ChildBudgetItem.Rules = await _budgetsDb.BudgetRules
                    .AsNoTracking()
                    .Where(rule => rule.BudgetItemId == component.ChildBudgetItem.Id)
                    .ToListAsync(ct);
                var transactions = await GetMatchingTransactionsAsync(component.ChildBudgetItem, ct);
                result.Add(_mapper.Map<BudgetComponent>(new BudgetComponentMappingSource(
                    component.ChildBudgetItem,
                    transactions.Sum(transaction => transaction.Amount),
                    transactions.Count,
                    component.IsExcluded)));
            }

            return result;
        }

        private async Task<HashSet<int>> GetBudgetCategoryIdsAffectedByCategoryAsync(
            int categoryId,
            CancellationToken ct)
        {
            var categoryExists = await _categorizationDb.TransactionCategories
                .AsNoTracking()
                .AnyAsync(category => category.Id == categoryId && category.UserId == _currentUser.UserId, ct);
            if (!categoryExists)
            {
                return [];
            }

            var categories = await _categorizationDb.TransactionCategories
                .AsNoTracking()
                .Where(category => category.UserId == _currentUser.UserId)
                .Select(category => new BudgetCategoryTreeNode(category.Id, category.ParentCategoryId))
                .ToListAsync(ct);
            var components = await _categorizationDb.TransactionCategoryComponents
                .AsNoTracking()
                .Where(component => component.UserId == _currentUser.UserId)
                .ToListAsync(ct);
            var usedCategoryIds = await _budgetsDb.BudgetItems
                .AsNoTracking()
                .Where(budgetItem => budgetItem.UserId == _currentUser.UserId)
                .Where(budgetItem => budgetItem.TransactionCategoryId.HasValue)
                .Select(budgetItem => budgetItem.TransactionCategoryId!.Value)
                .Distinct()
                .ToListAsync(ct);

            return usedCategoryIds
                .Where(usedCategoryId =>
                {
                    var dependencies = new HashSet<int>();
                    AddDependentCategoryIds(usedCategoryId, categories, components, dependencies, []);
                    return dependencies.Contains(categoryId);
                })
                .ToHashSet();
        }

        private async Task<string?> GetBudgetCategoryNameAsync(
            int? categoryId,
            CancellationToken ct)
        {
            if (!categoryId.HasValue)
            {
                return null;
            }

            return await _categorizationDb.TransactionCategories
                .AsNoTracking()
                .Where(category => category.UserId == _currentUser.UserId)
                .Where(category => category.Id == categoryId.Value)
                .Select(category => category.Name)
                .FirstOrDefaultAsync(ct);
        }

        private static void AddDependentCategoryIds(
            int categoryId,
            IReadOnlyList<BudgetCategoryTreeNode> categories,
            IReadOnlyList<TransactionCategoryComponentEntity> components,
            ISet<int> result,
            HashSet<int> visitedCategoryIds)
        {
            if (!visitedCategoryIds.Add(categoryId))
            {
                return;
            }

            result.Add(categoryId);

            foreach (var subcategory in categories.Where(category => category.ParentCategoryId == categoryId))
            {
                AddDependentCategoryIds(
                    subcategory.Id,
                    categories,
                    components,
                    result,
                    [.. visitedCategoryIds]);
            }

            foreach (var component in components.Where(component => component.ParentCategoryId == categoryId))
            {
                AddDependentCategoryIds(
                    component.ChildCategoryId,
                    categories,
                    components,
                    result,
                    [.. visitedCategoryIds]);
            }
        }

        private async Task EnsureBudgetDoesNotOverlapExistingBudgetsAsync(
            string budgetName,
            IReadOnlyList<BudgetRuleEntity> proposedRules,
            string? proposedCategoryName,
            IReadOnlyList<BudgetTransaction> proposedTransactions,
            int budgetId,
            DateTime salaryMonth,
            DateTime? fromDate,
            DateTime? toDate,
            int? excludeBudgetId,
            BudgetOverlapValidationContext context,
            CancellationToken ct)
        {
            if (proposedRules.Count == 0 && proposedTransactions.Count == 0)
            {
                return;
            }

            var month = AsUtcMonth(salaryMonth);
            var existingBudgets = await _budgetsDb.BudgetItems
                .AsNoTracking()
                .Include(budgetItem => budgetItem.Rules)
                .Include(budgetItem => budgetItem.Components)
                    .ThenInclude(component => component.ChildBudgetItem)
                .Where(budgetItem => budgetItem.UserId == _currentUser.UserId)
                .Where(budgetItem => budgetItem.BudgetId == budgetId)
                .Where(budgetItem => budgetItem.BudgetMonth == month)
                .Where(budgetItem => !budgetItem.IsSystemGenerated)
                .Where(budgetItem => budgetItem.Components.Count == 0)
                .Where(budgetItem => !excludeBudgetId.HasValue || budgetItem.Id != excludeBudgetId.Value)
                .ToListAsync(ct);

            if (proposedTransactions.Count == 0)
            {
                return;
            }

            var proposedTransactionSet = proposedTransactions
                .Select(BudgetTransactionAllocationKey.From)
                .ToHashSet();
            foreach (var existingBudget in existingBudgets)
            {
                if (!DateRangesOverlap(fromDate, toDate, existingBudget.FromDate, existingBudget.ToDate))
                {
                    continue;
                }

                var existingTransactions = await GetMatchingTransactionsAsync(existingBudget, ct);
                var overlappingTransaction = existingTransactions
                    .FirstOrDefault(transaction => proposedTransactionSet.Contains(BudgetTransactionAllocationKey.From(transaction)));
                if (overlappingTransaction == null)
                {
                    continue;
                }

                var existingRules = await GetEffectiveRulesAsync(existingBudget, ct);
                var proposedReason = DescribeBudgetSource(
                    proposedRules,
                    proposedCategoryName,
                    overlappingTransaction,
                    "new budget");
                var existingReason = DescribeBudgetSource(
                    existingRules,
                    existingBudget.TransactionCategoryName,
                    overlappingTransaction,
                    existingBudget.Name);

                throw new InvalidOperationException(BuildBudgetOverlapMessage(
                    budgetName,
                    existingBudget.Name,
                    overlappingTransaction,
                    proposedReason,
                    existingReason,
                    context));
            }
        }

        private static bool DateRangesOverlap(
            DateTime? leftFrom,
            DateTime? leftTo,
            DateTime? rightFrom,
            DateTime? rightTo)
        {
            if (!leftFrom.HasValue || !leftTo.HasValue || !rightFrom.HasValue || !rightTo.HasValue)
            {
                return true;
            }

            return leftFrom.Value.Date <= rightTo.Value.Date &&
                rightFrom.Value.Date <= leftTo.Value.Date;
        }

        private static string BuildBudgetOverlapMessage(
            string budgetName,
            string existingBudgetName,
            BudgetTransaction overlappingTransaction,
            string proposedReason,
            string existingReason,
            BudgetOverlapValidationContext context)
        {
            var budgetNameValue = budgetName.Trim();
            var transactionSummary =
                $"{overlappingTransaction.Date:dd MMM yyyy} '{overlappingTransaction.Description}' ({overlappingTransaction.Amount:C})";

            return context == BudgetOverlapValidationContext.CategoryUpdate
                ? $"Updating this category would make '{budgetNameValue}' overlap with '{existingBudgetName}' on {transactionSummary}. '{budgetNameValue}' source after the category change: {proposedReason}. '{existingBudgetName}' source: {existingReason}. A transaction can only belong to one budget."
                : $"'{budgetNameValue}' overlaps with '{existingBudgetName}' on {transactionSummary}. New budget source: {proposedReason}. Existing budget source: {existingReason}. A transaction can only belong to one budget.";
        }

        private static string DescribeBudgetSource(
            IReadOnlyList<BudgetRuleEntity> rules,
            string? categoryName,
            BudgetTransaction transaction,
            string budgetName)
        {
            var matchingRule = rules.FirstOrDefault(rule =>
                !rule.IsExcluded &&
                rule.DescriptionMatchType != EntityDescriptionMatchType.NotContains &&
                MatchesRule(rule, transaction));

            if (matchingRule != null)
            {
                var rule = FormatRule(matchingRule);
                return string.IsNullOrWhiteSpace(categoryName)
                    ? $"rule {rule}"
                    : $"category '{categoryName}' matched by rule {rule}";
            }

            var exclusionRule = rules.FirstOrDefault(rule =>
                !rule.IsExcluded &&
                rule.DescriptionMatchType == EntityDescriptionMatchType.NotContains &&
                MatchesRule(rule, transaction));

            if (exclusionRule != null)
            {
                var rule = FormatRule(exclusionRule);
                return string.IsNullOrWhiteSpace(categoryName)
                    ? $"exclusion rule {rule}"
                    : $"category '{categoryName}' matched by exclusion rule {rule}";
            }

            return string.IsNullOrWhiteSpace(categoryName)
                ? $"budget '{budgetName}'"
                : $"category '{categoryName}'";
        }

        private static bool RulesOverlap(BudgetRuleEntity left, BudgetRuleEntity right)
        {
            return RuleValueOverlaps(left.Provider, right.Provider) &&
                RuleValueOverlaps(left.Category, right.Category) &&
                DescriptionRuleOverlaps(
                    left.DescriptionValue,
                    left.DescriptionMatchType,
                    right.DescriptionValue,
                    right.DescriptionMatchType);
        }

        private static bool RuleValueOverlaps(string? left, string? right)
        {
            return string.IsNullOrWhiteSpace(left) ||
                string.IsNullOrWhiteSpace(right) ||
                string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private static bool DescriptionRuleOverlaps(
            string? left,
            EntityDescriptionMatchType? leftMatchType,
            string? right,
            EntityDescriptionMatchType? rightMatchType)
        {
            if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
            {
                return true;
            }

            var leftValue = left.Trim();
            var rightValue = right.Trim();

            if (leftMatchType == EntityDescriptionMatchType.NotContains ||
                rightMatchType == EntityDescriptionMatchType.NotContains)
            {
                if (leftMatchType == EntityDescriptionMatchType.NotContains &&
                    rightMatchType == EntityDescriptionMatchType.NotContains)
                {
                    return true;
                }

                var excluded = leftMatchType == EntityDescriptionMatchType.NotContains ? leftValue : rightValue;
                var included = leftMatchType == EntityDescriptionMatchType.NotContains ? rightValue : leftValue;

                return !included.Contains(excluded, StringComparison.OrdinalIgnoreCase);
            }

            if (leftMatchType == EntityDescriptionMatchType.Equals &&
                rightMatchType == EntityDescriptionMatchType.Equals)
            {
                return string.Equals(leftValue, rightValue, StringComparison.OrdinalIgnoreCase);
            }

            return leftValue.Contains(rightValue, StringComparison.OrdinalIgnoreCase) ||
                rightValue.Contains(leftValue, StringComparison.OrdinalIgnoreCase);
        }

        private static string FormatRule(BudgetRuleEntity rule)
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(rule.Provider))
            {
                parts.Add(rule.Provider.Trim());
            }

            if (!string.IsNullOrWhiteSpace(rule.Category))
            {
                parts.Add(rule.Category.Trim());
            }

            if (!string.IsNullOrWhiteSpace(rule.DescriptionValue))
            {
                parts.Add($"{FormatDescriptionMatchType(rule.DescriptionMatchType)} \"{rule.DescriptionValue.Trim()}\"");
            }

            return parts.Count == 0
                ? "with no filters"
                : $"'{string.Join(" + ", parts)}'";
        }

        private async Task EnsureComponentUpdateFitsParentAsync(
            BudgetItemEntity budget,
            decimal amount,
            int budgetId,
            DateTime salaryMonth,
            DateTime? fromDate,
            DateTime? toDate,
            CancellationToken ct)
        {
            var parentComponent = budget.ParentComponents.FirstOrDefault(component => !component.IsExcluded);
            if (parentComponent == null)
            {
                return;
            }

            var parent = parentComponent.ParentBudgetItem;
            var month = AsUtcMonth(salaryMonth);
            if (parent.BudgetId != budgetId || parent.BudgetMonth != month)
            {
                throw new InvalidOperationException("A component budget item must stay in the same budget month as its parent budget item.");
            }

            var normalizedFromDate = AsUtcDate(fromDate)!.Value;
            var normalizedToDate = AsUtcDate(toDate)!.Value;
            if (normalizedFromDate.Date < parent.FromDate!.Value.Date ||
                normalizedToDate.Date > parent.ToDate!.Value.Date)
            {
                throw new InvalidOperationException("A component budget item must stay within its parent budget item's period.");
            }

            var siblingAmounts = await _budgetsDb.BudgetComponents
                .AsNoTracking()
                .Where(component => component.ParentBudgetItemId == parent.Id)
                .Where(component => !component.IsExcluded)
                .Where(component => component.ChildBudgetItemId != budget.Id)
                .Select(component => component.ChildBudgetItem.Amount)
                .ToListAsync(ct);
            var siblingTotal = siblingAmounts.Sum();

            if (siblingTotal + amount > parent.Amount)
            {
                throw new InvalidOperationException("Component budget items cannot exceed the parent budget item amount.");
            }
        }

        private async Task<IReadOnlyList<Budget>> MapBudgetsAsync(
            IReadOnlyCollection<BudgetEntity> budgets,
            CancellationToken ct)
        {
            var result = new List<Budget>();

            foreach (var budget in budgets)
            {
                for (var month = budget.FromMonth; month <= budget.ToMonth; month = month.AddMonths(1))
                {
                    result.Add(await MapBudgetMonthAsync(budget, month, ct));
                }
            }

            return result
                .OrderByDescending(budget => budget.Month)
                .ThenByDescending(budget => budget.Id)
                .ToList();
        }

        private async Task<Budget> MapBudgetMonthAsync(BudgetEntity budget, DateTime month, CancellationToken ct)
        {
            var period = GetBudgetPeriod(month, budget.PayDay);
            var normalizedMonth = AsUtcMonth(month);
            var items = await ReadAllocatedBudgetAmountsAsync(budget.Id, normalizedMonth, ct);
            var userAllocated = items.Values.Sum();
            var hasSystemBudget = budget.IsCommitted &&
                await _budgetsDb.BudgetItems.AsNoTracking().AnyAsync(item =>
                    item.UserId == budget.UserId && item.BudgetId == budget.Id &&
                    item.BudgetMonth == normalizedMonth && item.IsSystemGenerated, ct);
            var systemAllocated = hasSystemBudget ? Math.Max(0m, budget.Amount - userAllocated) : 0m;

            return _mapper.Map<Budget>(new BudgetMappingSource(
                budget, month, period.Start, period.End, userAllocated + systemAllocated,
                budget.Amount - userAllocated, items.Count));
        }

        private static (DateTime FromMonth, DateTime ToMonth) ValidateBudgetRequest(
            decimal amount,
            int payDay,
            DateTime fromMonthValue,
            DateTime toMonthValue)
        {
            var fromMonth = AsUtcMonth(fromMonthValue);
            var toMonth = AsUtcMonth(toMonthValue);

            if (amount <= 0m)
            {
                throw new InvalidOperationException("Budget amount must be greater than zero.");
            }

            if (payDay is < 1 or > 31)
            {
                throw new InvalidOperationException("Pay day must be a valid day of the month.");
            }

            if (fromMonth > toMonth)
            {
                throw new InvalidOperationException("Budget start month cannot be after the end month.");
            }

            return (fromMonth, toMonth);
        }

        private async Task EnsureBudgetMonthsAreAvailableAsync(
            DateTime fromMonth,
            DateTime toMonth,
            int? excludeBudgetId,
            CancellationToken ct)
        {
            var hasOverlap = await _budgetsDb.Budgets
                .AsNoTracking()
                .Where(budgetPeriod => budgetPeriod.UserId == _currentUser.UserId)
                .Where(budgetPeriod => !excludeBudgetId.HasValue || budgetPeriod.Id != excludeBudgetId.Value)
                .AnyAsync(
                    budgetPeriod => budgetPeriod.FromMonth <= toMonth &&
                        budgetPeriod.ToMonth >= fromMonth,
                    ct);

            if (hasOverlap)
            {
                throw new InvalidOperationException(
                    "A budget is already set for one or more selected months. Edit the existing budget instead.");
            }
        }

        private async Task EnsureBudgetCanBeUpdatedAsync(
            int budgetId,
            CancellationToken ct)
        {
            var hasBudgetAllocations = await _budgetsDb.BudgetItems
                .AsNoTracking()
                .Where(budgetItem => budgetItem.UserId == _currentUser.UserId)
                .Where(budgetItem => budgetItem.BudgetId == budgetId)
                .AnyAsync(ct);

            if (hasBudgetAllocations)
            {
                throw new InvalidOperationException(
                    "This budget has already been confirmed and can no longer be changed.");
            }
        }

        private async Task EnsureSelectedBudgetPeriodStartedAsync(int budgetId, DateTime month, CancellationToken ct)
        {
            var today = GetCurrentBudgetDate();
            var firstPossibleActiveMonth = AsUtcMonth(today);
            if (month < firstPossibleActiveMonth || month > firstPossibleActiveMonth.AddMonths(1))
            {
                return;
            }

            var budget = await _budgetsDb.Budgets.SingleOrDefaultAsync(candidate =>
                candidate.Id == budgetId && candidate.UserId == _currentUser.UserId && candidate.IsCommitted, ct);
            if (budget == null || GetActiveBudgetMonth(budget, today) != month)
            {
                return;
            }

            var created = await CreateStartedBudgetPeriodsAsync(budget, today, ct);
            await _budgetsDb.SaveChangesAsync(ct);
            if (created != null)
            {
                await _budgetPeriodNotificationService.NotifyBudgetPeriodsCreatedAsync([created], ct);
            }
        }

        private async Task EnsureStartedBudgetPeriodsAsync(CancellationToken ct)
        {
            var today = GetCurrentBudgetDate();
            var createdPeriods = new List<CreatedBudgetPeriod>();
            var budgets = await _budgetsDb.Budgets
                .Where(budgetPeriod => budgetPeriod.UserId == _currentUser.UserId && budgetPeriod.IsCommitted)
                .OrderBy(budgetPeriod => budgetPeriod.FromMonth)
                .ToListAsync(ct);

            foreach (var budget in budgets)
            {
                var createdPeriod = await CreateStartedBudgetPeriodsAsync(budget, today, ct);
                if (createdPeriod != null)
                {
                    createdPeriods.Add(createdPeriod);
                }
            }

            await _budgetsDb.SaveChangesAsync(ct);
            await _budgetPeriodNotificationService.NotifyBudgetPeriodsCreatedAsync(createdPeriods, ct);
        }

        /// <inheritdoc />
        public async Task<BudgetPeriodCreationResult> CreateStartedBudgetPeriodsAsync(CancellationToken ct = default)
        {
            var today = GetCurrentBudgetDate();
            var createdPeriods = new List<CreatedBudgetPeriod>();
            var activeSalaryPeriodExists = false;
            var budgets = await _budgetsDb.Budgets
                .Where(budgetPeriod => budgetPeriod.IsCommitted)
                .OrderBy(budgetPeriod => budgetPeriod.UserId)
                .ThenBy(budgetPeriod => budgetPeriod.FromMonth)
                .ToListAsync(ct);

            foreach (var budget in budgets)
            {
                if (GetActiveBudgetMonth(budget, today).HasValue)
                {
                    activeSalaryPeriodExists = true;
                }

                var createdPeriod = await CreateStartedBudgetPeriodsAsync(budget, today, ct);
                if (createdPeriod != null)
                {
                    createdPeriods.Add(createdPeriod);
                }
            }

            await _budgetsDb.SaveChangesAsync(ct);

            return new BudgetPeriodCreationResult(createdPeriods, activeSalaryPeriodExists);
        }

        private async Task<CreatedBudgetPeriod?> CreateStartedBudgetPeriodsAsync(
            BudgetEntity budget,
            DateTime today,
            CancellationToken ct)
        {
            var activeMonth = GetActiveBudgetMonth(budget, today);
            return activeMonth.HasValue
                ? await CreateBudgetPeriodItemsAsync(budget, activeMonth.Value, ct)
                : null;
        }

        private async Task<CreatedBudgetPeriod?> CreateBudgetPeriodItemsAsync(
            BudgetEntity budget,
            DateTime month,
            CancellationToken ct,
            int recurringBudgetCount = 0)
        {
            var unallocatedSystemBudgetCreated = await CreateSystemBudgetAsync(budget, month, SystemBudgetName, "budget", ct);
            await CreateSystemBudgetAsync(budget, month, IncomeSystemBudgetName, "income", ct);

            if (!unallocatedSystemBudgetCreated)
            {
                return null;
            }

            var period = GetBudgetPeriod(month, budget.PayDay);
            return new CreatedBudgetPeriod(
                budget.UserId,
                month,
                period.Start,
                period.End,
                1 + recurringBudgetCount);
        }

        private async Task<bool> CreateSystemBudgetAsync(
            BudgetEntity budget,
            DateTime salaryMonth,
            string name,
            string icon,
            CancellationToken ct)
        {
            var normalizedMonth = AsUtcMonth(salaryMonth);
            var period = GetBudgetPeriod(normalizedMonth, budget.PayDay);
            var budgetId = budget.Id;
            var userId = budget.UserId;
            var query = _budgetsDb.BudgetItems
                .AsNoTracking()
                .Where(item => item.UserId == userId &&
                    item.BudgetId == budgetId &&
                    item.BudgetMonth == normalizedMonth &&
                    item.IsSystemGenerated);

            query = IsIncomeSystemBudgetName(name)
                ? query.Where(item => item.Name == IncomeSystemBudgetName)
                : query.Where(item => item.Name != IncomeSystemBudgetName);

            var exists = await query.AnyAsync(ct);

            if (exists)
            {
                return false;
            }

            _budgetsDb.BudgetItems.Add(new BudgetItemEntity
            {
                UserId = budget.UserId,
                Name = name,
                Icon = icon,
                Amount = 0m,
                IsSystemGenerated = true,
                BudgetId = budget.Id,
                Budget = budget,
                BudgetMonth = normalizedMonth,
                FromDate = period.Start,
                ToDate = period.End,
                CreatedAtUtc = DateTime.UtcNow
            });

            return true;
        }

        private static bool IsIncomeSystemBudget(BudgetItemEntity budget)
        {
            return budget.IsSystemGenerated &&
                IsIncomeSystemBudgetName(budget.Name);
        }

        private static bool IsIncomeSystemBudgetName(string? name)
        {
            return string.Equals(name, IncomeSystemBudgetName, StringComparison.OrdinalIgnoreCase);
        }

        private static string GetSystemBudgetName(BudgetItemEntity budget)
        {
            if (IsIncomeSystemBudget(budget))
            {
                return IncomeSystemBudgetName;
            }

            return SystemBudgetName;
        }

        private async Task<List<BudgetItemEntity>> ReadRecurringBudgetItemsAsync(
            string userId, DateTime targetMonth, CancellationToken ct)
        {
            var sourceMonth = AsUtcMonth(targetMonth).AddMonths(-1);
            return await _budgetsDb.BudgetItems.AsNoTracking()
                .Include(item => item.Rules)
                .Include(item => item.Components)
                .AsSplitQuery()
                .Where(item => item.UserId == userId && item.BudgetMonth == sourceMonth &&
                    item.IsRecurring && !item.IsSystemGenerated)
                .OrderBy(item => item.ParentComponents.Count)
                .ThenBy(item => item.Name)
                .ToListAsync(ct);
        }

        private async Task<int> CreateRecurringBudgetsAsync(
            BudgetEntity budget,
            DateTime salaryMonth,
            IReadOnlyList<RecurringBudgetItemSelection>? selection,
            CancellationToken ct)
        {
            var targetMonth = AsUtcMonth(salaryMonth);
            var sourceMonth = targetMonth.AddMonths(-1);
            var targetPeriod = GetBudgetPeriod(targetMonth, budget.PayDay);
            var sourcePeriod = GetBudgetPeriod(sourceMonth, budget.PayDay);
            var sourceBudgets = await ReadRecurringBudgetItemsAsync(budget.UserId, targetMonth, ct);
            var eligibleIds = sourceBudgets.Select(item => item.Id).ToHashSet();
            var selected = selection ?? sourceBudgets.Select(item => new RecurringBudgetItemSelection(item.Id, item.Amount)).ToList();
            if (selected.Any(item => !eligibleIds.Contains(item.Id) || item.Amount <= 0m ||
                    decimal.Round(item.Amount, 2) != item.Amount) ||
                selected.Select(item => item.Id).Distinct().Count() != selected.Count)
            {
                throw new InvalidOperationException("Choose valid recurring items and enter positive amounts with up to two decimal places.");
            }

            var amounts = selected.ToDictionary(item => item.Id, item => item.Amount);
            var includedChildIds = new HashSet<int>();
            foreach (var parent in sourceBudgets.Where(item => amounts.ContainsKey(item.Id)))
            {
                var children = parent.Components.Where(component => !component.IsExcluded &&
                    amounts.ContainsKey(component.ChildBudgetItemId)).Select(component => component.ChildBudgetItemId).Distinct().ToList();
                if (children.Sum(id => amounts[id]) > amounts[parent.Id])
                {
                    throw new InvalidOperationException("Recurring component amounts cannot exceed their parent budget item amount.");
                }

                includedChildIds.UnionWith(children);
            }

            if (amounts.Where(item => !includedChildIds.Contains(item.Key)).Sum(item => item.Value) > budget.Amount)
            {
                throw new InvalidOperationException("The recurring items exceed this budget amount. Choose fewer items or adjust their amounts before saving.");
            }

            if (amounts.Count == 0)
            {
                return 0;
            }

            var copiedBySourceId = new Dictionary<int, BudgetItemEntity>();
            var copiedBudgetCount = 0;
            foreach (var sourceBudget in sourceBudgets.Where(item => amounts.ContainsKey(item.Id)))
            {
                var shiftedDates = ShiftBudgetDateRange(
                    sourceBudget,
                    sourcePeriod,
                    targetPeriod);
                var copiedBudget = new BudgetItemEntity
                {
                    UserId = budget.UserId,
                    Name = sourceBudget.Name,
                    Icon = NormalizeBudgetIcon(sourceBudget.Icon),
                    Amount = amounts[sourceBudget.Id],
                    IsRecurring = sourceBudget.IsRecurring,
                    IsMinimumAmount = sourceBudget.IsMinimumAmount,
                    BudgetId = budget.Id,
                    Budget = budget,
                    BudgetMonth = targetMonth,
                    FromDate = shiftedDates.FromDate,
                    ToDate = shiftedDates.ToDate,
                    TransactionCategoryId = sourceBudget.TransactionCategoryId,
                    TransactionCategoryName = sourceBudget.TransactionCategoryName,
                    CreatedAtUtc = DateTime.UtcNow
                };

                foreach (var rule in sourceBudget.Rules)
                {
                    copiedBudget.Rules.Add(new BudgetRuleEntity
                    {
                        UserId = budget.UserId,
                        Provider = rule.Provider,
                        Category = rule.Category,
                        DescriptionValue = rule.DescriptionValue,
                        DescriptionMatchType = rule.DescriptionMatchType,
                        IsExcluded = rule.IsExcluded,
                        Name = rule.Name
                    });
                }

                _budgetsDb.BudgetItems.Add(copiedBudget);
                copiedBySourceId[sourceBudget.Id] = copiedBudget;
                copiedBudgetCount++;
            }

            await _budgetsDb.SaveChangesAsync(ct);

            foreach (var sourceBudget in sourceBudgets)
            {
                if (!copiedBySourceId.TryGetValue(sourceBudget.Id, out var copiedBudget))
                {
                    continue;
                }

                foreach (var sourceComponent in sourceBudget.Components)
                {
                    if (!copiedBySourceId.TryGetValue(sourceComponent.ChildBudgetItemId, out var copiedChildBudgetItem) ||
                        copiedBudget.Components.Any(component => component.ChildBudgetItemId == copiedChildBudgetItem.Id))
                    {
                        continue;
                    }

                    copiedBudget.Components.Add(new BudgetComponentEntity
                    {
                        UserId = budget.UserId,
                        ChildBudgetItemId = copiedChildBudgetItem.Id,
                        ChildBudgetItem = copiedChildBudgetItem,
                        IsExcluded = sourceComponent.IsExcluded
                    });
                }
            }

            return copiedBudgetCount;
        }

        private static DateTime? GetActiveBudgetMonth(BudgetEntity budget, DateTime today)
        {
            for (var month = budget.FromMonth; month <= budget.ToMonth; month = month.AddMonths(1))
            {
                var normalizedMonth = AsUtcMonth(month);
                var period = GetBudgetPeriod(normalizedMonth, budget.PayDay);
                if (period.Start.Date <= today.Date && today.Date <= period.End.Date)
                {
                    return normalizedMonth;
                }
            }

            return null;
        }

        private static (DateTime? FromDate, DateTime? ToDate) ShiftBudgetDateRange(
            BudgetItemEntity sourceBudget,
            (DateTime Start, DateTime End) sourcePeriod,
            (DateTime Start, DateTime End) targetPeriod)
        {
            return (
                ShiftDate(sourceBudget.FromDate, sourcePeriod.Start, targetPeriod.Start, targetPeriod.End),
                ShiftDate(sourceBudget.ToDate, sourcePeriod.Start, targetPeriod.Start, targetPeriod.End));
        }

        private static DateTime? ShiftDate(
            DateTime? sourceDate,
            DateTime sourcePeriodStart,
            DateTime targetPeriodStart,
            DateTime targetPeriodEnd)
        {
            if (!sourceDate.HasValue)
            {
                return null;
            }

            var offset = Math.Max(0, (sourceDate.Value.Date - sourcePeriodStart.Date).Days);
            var shifted = targetPeriodStart.AddDays(offset);
            return shifted > targetPeriodEnd ? targetPeriodEnd : shifted;
        }

        private async Task<BudgetEntity> GetValidatedBudgetAsync(
            int budgetId,
            DateTime salaryMonth,
            decimal amount,
            DateTime? fromDate,
            DateTime? toDate,
            int? excludeBudgetId,
            CancellationToken ct)
        {
            var month = AsUtcMonth(salaryMonth);
            var budget = await _budgetsDb.Budgets
                .FirstOrDefaultAsync(
                    item => item.Id == budgetId &&
                        item.UserId == _currentUser.UserId,
                    ct);

            if (budget == null)
            {
                throw new InvalidOperationException("Budget month not found.");
            }

            if (month < budget.FromMonth || month > budget.ToMonth)
            {
                throw new InvalidOperationException("The budget item's month is outside the budget date range.");
            }

            if (!budget.IsCommitted)
            {
                throw new InvalidOperationException("Confirm the budget before creating budget items for it.");
            }

            EnsureBudgetPeriodCanBeModified(budget);

            var period = GetBudgetPeriod(month, budget.PayDay);
            if (fromDate!.Value.Date < period.Start.Date || toDate!.Value.Date > period.End.Date)
            {
                throw new InvalidOperationException(
                    $"Budget item period must fall within the selected budget period ({period.Start:dd MMM yyyy} - {period.End:dd MMM yyyy}).");
            }

            var allocated = await GetAllocatedBudgetAmountAsync(budget.Id, month, excludeBudgetId, ct);
            var available = budget.Amount - allocated;

            if (amount > available)
            {
                throw new InvalidOperationException(
                    $"Only {available.ToString("C", CurrencyCulture)} is available from the selected budget month.");
            }

            return budget;
        }

        private static void EnsureBudgetPeriodCanBeModified(BudgetEntity budget)
        {
            if (budget.IsFinalized)
            {
                throw new InvalidOperationException(
                    "This budget has been finalized. Its budget items can no longer be added, changed, or removed.");
            }
        }

        private async Task<decimal> GetAllocatedBudgetAmountAsync(
            int budgetId,
            DateTime salaryMonth,
            int? excludeBudgetId,
            CancellationToken ct)
        {
            var month = AsUtcMonth(salaryMonth);
            var allocatedAmounts = await _budgetsDb.BudgetItems
                .AsNoTracking()
                .Where(budgetItem => budgetItem.UserId == _currentUser.UserId)
                .Where(budgetItem => budgetItem.BudgetId == budgetId)
                .Where(budgetItem => budgetItem.BudgetMonth == month)
                .Where(budgetItem => !budgetItem.IsSystemGenerated)
                .Where(budgetItem => !budgetItem.ParentComponents.Any(component => !component.IsExcluded))
                .Where(budgetItem => !excludeBudgetId.HasValue || budgetItem.Id != excludeBudgetId.Value)
                .Select(budgetItem => budgetItem.Amount)
                .ToListAsync(ct);

            return allocatedAmounts.Sum();
        }

        private async Task<Dictionary<int, decimal>> ReadAllocatedBudgetAmountsAsync(
            int budgetId,
            DateTime month,
            CancellationToken ct)
        {
            return await _budgetsDb.BudgetItems
                .AsNoTracking()
                .Where(item => item.UserId == _currentUser.UserId && item.BudgetId == budgetId && item.BudgetMonth == month)
                .Where(item => !item.IsSystemGenerated && !item.ParentComponents.Any(component => !component.IsExcluded))
                .Select(item => new { item.Id, item.Amount })
                .ToDictionaryAsync(item => item.Id, item => item.Amount, ct);
        }

        private async Task<TransactionCategoryEntity?> GetBudgetCategoryAsync(
            int? transactionCategoryId,
            CancellationToken ct)
        {
            if (!transactionCategoryId.HasValue)
            {
                return null;
            }

            var category = await _categorizationDb.TransactionCategories
                .AsNoTracking()
                .Include(item => item.Rules)
                .FirstOrDefaultAsync(
                    item => item.Id == transactionCategoryId.Value &&
                        item.UserId == _currentUser.UserId,
                    ct);

            if (category == null)
            {
                throw new InvalidOperationException("Transaction category not found.");
            }

            return category;
        }

        private static IReadOnlyList<BudgetRuleEntity> BuildEffectiveRulesForRequest(
            TransactionCategoryEntity? category,
            IReadOnlyList<CreateBudgetRuleRequest> rules)
        {
            if (category != null)
            {
                return category.Rules
                    .Select(rule => new BudgetRuleEntity
                    {
                        UserId = rule.UserId,
                        Provider = rule.Provider,
                        Category = rule.Category,
                        DescriptionValue = rule.DescriptionValue,
                        DescriptionMatchType = rule.DescriptionMatchType,
                        Name = rule.Name
                    })
                    .Concat(rules.Select(ToRuleEntity))
                    .ToList();
            }

            return rules.Select(ToRuleEntity).ToList();
        }

        private static BudgetRuleEntity ToRuleEntity(CreateBudgetRuleRequest request)
        {
            return new BudgetRuleEntity
            {
                Provider = Clean(request.Provider),
                Category = Clean(request.Category),
                DescriptionValue = Clean(request.DescriptionValue),
                DescriptionMatchType = string.IsNullOrWhiteSpace(request.DescriptionValue)
                    ? null
                    : ToEntityMatchType(request.DescriptionMatchType),
                Name = Clean(request.Name)
            };
        }

        private static bool DescriptionMatches(BudgetRuleEntity rule, string description)
        {
            if (string.IsNullOrWhiteSpace(rule.DescriptionValue))
            {
                return true;
            }

            var value = rule.DescriptionValue.Trim();
            return rule.DescriptionMatchType switch
            {
                EntityDescriptionMatchType.Equals => string.Equals(description, value, StringComparison.OrdinalIgnoreCase),
                EntityDescriptionMatchType.NotContains => !ContainsRulePhrase(description, value),
                _ => ContainsRulePhrase(description, value)
            };
        }

        private static bool ContainsRulePhrase(string description, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return true;
            }

            // Preserve the existing term-start boundary while allowing the provider to append a subword.
            return Regex.IsMatch(
                description,
                $@"(?<![A-Za-z0-9]){Regex.Escape(value.Trim())}",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private static string FormatDescriptionMatchType(EntityDescriptionMatchType? matchType)
        {
            return matchType switch
            {
                EntityDescriptionMatchType.Equals => "equals",
                EntityDescriptionMatchType.NotContains => "does not contain",
                _ => "contains"
            };
        }

        private static EntityDescriptionMatchType? ToEntityMatchType(KMLabs.ZakaInsights.DTOs.Rules.DescriptionMatchType? matchType)
        {
            return matchType switch
            {
                KMLabs.ZakaInsights.DTOs.Rules.DescriptionMatchType.Equals => EntityDescriptionMatchType.Equals,
                KMLabs.ZakaInsights.DTOs.Rules.DescriptionMatchType.Contains => EntityDescriptionMatchType.Contains,
                KMLabs.ZakaInsights.DTOs.Rules.DescriptionMatchType.NotContains => EntityDescriptionMatchType.NotContains,
                null => null,
                _ => throw new InvalidOperationException("Description match type is required.")
            };
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static string NormalizeBudgetIcon(string? icon)
        {
            return string.IsNullOrWhiteSpace(icon)
                ? "budget"
                : icon.Trim();
        }

        private static DateTime? AsUtcDate(DateTime? value)
        {
            return value.HasValue
                ? DateTime.SpecifyKind(value.Value.Date, DateTimeKind.Utc)
                : null;
        }

        private static DateTime GetCurrentBudgetDate()
        {
            return DateTime.SpecifyKind(DateTime.Now.Date, DateTimeKind.Utc);
        }

        private static DateTime AsUtcMonth(DateTime value)
        {
            return DateTime.SpecifyKind(new DateTime(value.Year, value.Month, 1), DateTimeKind.Utc);
        }

        private static (DateTime Start, DateTime End) GetBudgetPeriod(DateTime salaryMonth, int payDay)
        {
            var nextPayDay = DateTime.SpecifyKind(
                new DateTime(
                    salaryMonth.Year,
                    salaryMonth.Month,
                    GetClampedDay(salaryMonth.Year, salaryMonth.Month, payDay)),
                DateTimeKind.Utc);
            var end = nextPayDay.AddDays(-1);
            var previousMonth = salaryMonth.AddMonths(-1);
            var start = DateTime.SpecifyKind(
                new DateTime(
                    previousMonth.Year,
                    previousMonth.Month,
                    GetClampedDay(previousMonth.Year, previousMonth.Month, payDay)),
                DateTimeKind.Utc);

            return (start, end);
        }

        private static int GetClampedDay(int year, int month, int day)
        {
            return Math.Min(day, DateTime.DaysInMonth(year, month));
        }

        private static IReadOnlyList<TransactionDescriptionGroup> BuildDescriptionGroups(
            IEnumerable<TransactionRuleOptionSource> values)
        {
            return values
                .Where(value => !string.IsNullOrWhiteSpace(value.Category) &&
                    !string.IsNullOrWhiteSpace(value.Description))
                .GroupBy(value => value.Category, StringComparer.OrdinalIgnoreCase)
                .Select(group => new TransactionDescriptionGroup(
                    group.Key,
                    group
                        .Select(value => value.Description)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(description => description)
                        .ToList()))
                .OrderBy(group => group.Category)
                .ToList();
        }

        private sealed record TransactionRuleOptionSource(string Category, string Description);

        private enum BudgetOverlapValidationContext
        {
            BudgetChange,
            CategoryUpdate
        }

        private sealed record BudgetCategoryTreeNode(int Id, int? ParentCategoryId);

        private sealed record ValidatedBudgetComponent(BudgetItemEntity BudgetItem, bool IsExcluded);

        private sealed record BudgetTransactionAllocationKey(
            string Provider,
            DateTime Date,
            string Description,
            string Category,
            decimal Amount)
        {
            public static BudgetTransactionAllocationKey From(BudgetTransaction transaction)
            {
                return new BudgetTransactionAllocationKey(
                    transaction.Provider.Trim().ToUpperInvariant(),
                    transaction.Date.Date,
                    transaction.Description.Trim().ToUpperInvariant(),
                    transaction.Category.Trim().ToUpperInvariant(),
                    transaction.Amount);
            }
        }

        private sealed record BudgetTransactionCandidate(
            BudgetTransaction BudgetTransaction,
            ZInTransaction QueryTransaction);
    }
}
