using System.Text.RegularExpressions;
using System.Transactions;
using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Models.Budgets;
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
using BudgetComponentEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetComponent;
using BudgetEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.Budget;
using BudgetRuleEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetRule;
using BudgetSalaryEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetSalary;
using EntityDescriptionMatchType = KMLabs.ZakaInsights.DataAccess.Rules.DescriptionMatchType;
using TransactionCategoryComponentEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.TransactionCategoryComponent;
using TransactionCategoryEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.TransactionCategory;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class BudgetService : IBudgetService, IBudgetPeriodAutomationService
    {
        private const string SystemBudgetName = "Unallocated spend";
        private const string IncomeSystemBudgetName = "Income";

        private readonly BudgetsDbContext _budgetsDb;
        private readonly CategorizationDbContext _categorizationDb;
        private readonly ICapitecBankService _capitecBankService;
        private readonly IDiscoveryBankService _discoveryBankService;
        private readonly ITransactionCategorizationService _transactionCategorizationService;
        private readonly ISalaryService _salaryService;
        private readonly IUserSettingsService _userSettingsService;
        private readonly IBudgetPeriodNotificationService _budgetPeriodNotificationService;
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
        /// <param name="budgetPeriodNotificationService">The budget period notification service.</param>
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
            IBudgetPeriodNotificationService budgetPeriodNotificationService,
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
            _budgetPeriodNotificationService = budgetPeriodNotificationService;
            _currentUser = currentUser;
            _logger = logger;
            _mapper = mapper;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<Budget>> GetBudgetsAsync(CancellationToken ct = default)
        {
            await EnsureStartedBudgetPeriodsAsync(ct);

            var budgets = await _budgetsDb.Budgets
                .AsNoTracking()
                .Include(budget => budget.Salary)
                .Include(budget => budget.Rules)
                .Include(budget => budget.Components)
                    .ThenInclude(component => component.ChildBudget)
                .Include(budget => budget.ParentComponents)
                    .ThenInclude(component => component.ParentBudget)
                .Where(budget => budget.UserId == _currentUser.UserId)
                .OrderBy(budget => budget.IsSystemGenerated)
                .ThenBy(budget => budget.Name)
                .ToListAsync(ct);

            return await MapBudgetsAsync(budgets, ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetSalary>> GetSalariesAsync(CancellationToken ct = default)
        {
            await EnsureStartedBudgetPeriodsAsync(ct);

            var salaries = await _budgetsDb.BudgetSalaries
                .AsNoTracking()
                .Where(salary => salary.UserId == _currentUser.UserId)
                .OrderByDescending(salary => salary.FromMonth)
                .ToListAsync(ct);

            return await MapSalariesAsync(salaries, ct);
        }

        /// <inheritdoc />
        public async Task<BudgetPeriodProposal> GetBudgetPeriodProposalAsync(
            DateTime budgetMonth,
            CancellationToken ct = default)
        {
            var normalizedBudgetMonth = AsUtcMonth(budgetMonth);
            var requiredPaySlipMonth = normalizedBudgetMonth.AddMonths(-1);
            var paySlip = await _salaryService.GetPaySlipAsync(requiredPaySlipMonth, ct);
            if (paySlip == null)
            {
                throw new InvalidOperationException(
                    $"No payslip was found for {requiredPaySlipMonth:MMMM yyyy}. " +
                    $"Upload that payslip before creating the {normalizedBudgetMonth:MMMM yyyy} budget period.");
            }

            return new BudgetPeriodProposal(
                normalizedBudgetMonth,
                paySlip.NettPay);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetSalary>> CreateSalaryAsync(
            CreateBudgetSalaryRequest request,
            CancellationToken ct = default)
        {
            var (fromMonth, toMonth) = ValidateSalaryRequest(
                request.Amount,
                request.PayDay,
                request.FromMonth,
                request.ToMonth);
            if (fromMonth != toMonth)
            {
                throw new InvalidOperationException(
                    "Create one budget period at a time.");
            }

            await GetBudgetPeriodProposalAsync(fromMonth, ct);
            if (!request.Confirmed)
            {
                throw new InvalidOperationException("Confirm the salary before saving it.");
            }

            await EnsureSalaryMonthsAreAvailableAsync(fromMonth, toMonth, null, ct);

            await using var transaction = await _budgetsDb.Database.BeginTransactionAsync(ct);
            var salary = new BudgetSalaryEntity
            {
                UserId = _currentUser.UserId,
                Amount = request.Amount,
                PayDay = request.PayDay,
                FromMonth = fromMonth,
                ToMonth = toMonth,
                IsCommitted = true,
                CreatedAtUtc = DateTime.UtcNow
            };

            _budgetsDb.BudgetSalaries.Add(salary);
            await _budgetsDb.SaveChangesAsync(ct);
            var createdPeriod = await CreateStartedBudgetPeriodsAsync(salary, GetCurrentBudgetDate(), ct);
            await _budgetsDb.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            if (createdPeriod != null)
            {
                await _budgetPeriodNotificationService.NotifyBudgetPeriodsCreatedAsync([createdPeriod], ct);
            }

            return await MapSalariesAsync(new[] { salary }, ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetSalary>> UpdateSalaryAsync(
            int id,
            UpdateBudgetSalaryRequest request,
            CancellationToken ct = default)
        {
            var (fromMonth, toMonth) = ValidateSalaryRequest(
                request.Amount,
                request.PayDay,
                request.FromMonth,
                request.ToMonth);
            await EnsureSalaryMonthsAreAvailableAsync(fromMonth, toMonth, id, ct);

            var salary = await _budgetsDb.BudgetSalaries
                .FirstOrDefaultAsync(
                    item => item.Id == id &&
                        item.UserId == _currentUser.UserId,
                    ct);

            if (salary == null)
            {
                throw new InvalidOperationException("Salary allocation not found.");
            }

            await EnsureSalaryCanBeUpdatedAsync(
                salary.Id,
                ct);

            salary.Amount = request.Amount;
            salary.PayDay = request.PayDay;
            salary.FromMonth = fromMonth;
            salary.ToMonth = toMonth;

            await _budgetsDb.SaveChangesAsync(ct);
            var createdPeriod = await CreateStartedBudgetPeriodsAsync(salary, GetCurrentBudgetDate(), ct);
            await _budgetsDb.SaveChangesAsync(ct);
            if (createdPeriod != null)
            {
                await _budgetPeriodNotificationService.NotifyBudgetPeriodsCreatedAsync([createdPeriod], ct);
            }

            return await MapSalariesAsync(new[] { salary }, ct);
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
        public async Task<Budget> CreateBudgetAsync(CreateBudgetRequest request, CancellationToken ct = default)
        {
            ValidateBudget(
                request.Name,
                request.Amount,
                request.SalaryId,
                request.SalaryMonth,
                request.FromDate,
                request.ToDate,
                request.TransactionCategoryId,
                request.Rules,
                request.ComponentBudgetIds,
                request.ExcludedComponentBudgetIds);
            var category = await GetBudgetCategoryAsync(request.TransactionCategoryId, ct);
            var salary = await ValidateSalaryAllocationAsync(
                request.SalaryId,
                request.SalaryMonth,
                request.Amount,
                request.FromDate,
                request.ToDate,
                null,
                ct);
            var components = await GetValidatedComponentsAsync(
                request.ComponentBudgetIds,
                request.ExcludedComponentBudgetIds,
                request.Amount,
                request.SalaryId,
                request.SalaryMonth,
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
                request.SalaryId,
                request.SalaryMonth,
                request.FromDate,
                request.ToDate,
                null,
                BudgetOverlapValidationContext.BudgetChange,
                ct);

            var budget = new BudgetEntity
            {
                UserId = _currentUser.UserId,
                Name = request.Name.Trim(),
                Icon = NormalizeBudgetIcon(request.Icon),
                Amount = request.Amount,
                IsRecurring = request.IsRecurring,
                SalaryId = salary.Id,
                Salary = salary,
                SalaryMonth = AsUtcMonth(request.SalaryMonth),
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
                    ChildBudgetId = childBudget.Budget.Id,
                    ChildBudget = childBudget.Budget,
                    IsExcluded = childBudget.IsExcluded
                });
            }

            _budgetsDb.Budgets.Add(budget);
            await _budgetsDb.SaveChangesAsync(ct);

            return (await MapBudgetsAsync(new[] { budget }, ct)).Single();
        }

        /// <inheritdoc />
        public async Task<Budget> UpdateBudgetAsync(int id, UpdateBudgetRequest request, CancellationToken ct = default)
        {
            ValidateBudget(
                request.Name,
                request.Amount,
                request.SalaryId,
                request.SalaryMonth,
                request.FromDate,
                request.ToDate,
                request.TransactionCategoryId,
                request.Rules,
                request.ComponentBudgetIds,
                request.ExcludedComponentBudgetIds);
            var category = await GetBudgetCategoryAsync(request.TransactionCategoryId, ct);
            var salary = await ValidateSalaryAllocationAsync(
                request.SalaryId,
                request.SalaryMonth,
                request.Amount,
                request.FromDate,
                request.ToDate,
                id,
                ct);
            var components = await GetValidatedComponentsAsync(
                request.ComponentBudgetIds,
                request.ExcludedComponentBudgetIds,
                request.Amount,
                request.SalaryId,
                request.SalaryMonth,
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
                request.SalaryId,
                request.SalaryMonth,
                request.FromDate,
                request.ToDate,
                id,
                BudgetOverlapValidationContext.BudgetChange,
                ct);

            var budget = await _budgetsDb.Budgets
                .Include(budget => budget.Rules)
                .Include(budget => budget.Components)
                    .ThenInclude(component => component.ChildBudget)
                .Include(budget => budget.ParentComponents)
                    .ThenInclude(component => component.ParentBudget)
                .FirstOrDefaultAsync(budget => budget.Id == id && budget.UserId == _currentUser.UserId, ct);

            if (budget == null)
            {
                throw new InvalidOperationException("Budget not found.");
            }

            if (budget.IsSystemGenerated)
            {
                throw new InvalidOperationException("This budget is managed by ZakaInsights and cannot be changed.");
            }

            budget.Name = request.Name.Trim();
            budget.Icon = NormalizeBudgetIcon(request.Icon);
            budget.Amount = request.Amount;
            budget.IsRecurring = request.IsRecurring;
            budget.SalaryId = salary.Id;
            budget.Salary = salary;
            budget.SalaryMonth = AsUtcMonth(request.SalaryMonth);
            budget.FromDate = AsUtcDate(request.FromDate);
            budget.ToDate = AsUtcDate(request.ToDate);
            budget.TransactionCategoryId = category?.Id;
            budget.TransactionCategoryName = category?.Name;

            await EnsureComponentUpdateFitsParentAsync(
                budget,
                request.Amount,
                request.SalaryId,
                request.SalaryMonth,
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

            return (await MapBudgetsAsync(new[] { budget }, ct)).Single();
        }

        private void SyncBudgetComponents(
            BudgetEntity budget,
            IReadOnlyCollection<ValidatedBudgetComponent> childBudgets)
        {
            var selectedChildIds = childBudgets
                .Select(childBudget => childBudget.Budget.Id)
                .ToHashSet();

            var removedComponents = budget.Components
                .Where(component => !selectedChildIds.Contains(component.ChildBudgetId))
                .ToList();

            foreach (var component in removedComponents)
            {
                budget.Components.Remove(component);
                _budgetsDb.BudgetComponents.Remove(component);
            }

            var existingChildIds = budget.Components
                .Select(component => component.ChildBudgetId)
                .ToHashSet();

            foreach (var childBudget in childBudgets.Where(childBudget => !existingChildIds.Contains(childBudget.Budget.Id)))
            {
                budget.Components.Add(new BudgetComponentEntity
                {
                    UserId = _currentUser.UserId,
                    ChildBudgetId = childBudget.Budget.Id,
                    ChildBudget = childBudget.Budget,
                    IsExcluded = childBudget.IsExcluded
                });
            }

            foreach (var component in budget.Components)
            {
                var matchingComponent = childBudgets.FirstOrDefault(childBudget => childBudget.Budget.Id == component.ChildBudgetId);
                if (matchingComponent != null)
                {
                    component.IsExcluded = matchingComponent.IsExcluded;
                }
            }
        }

        /// <inheritdoc />
        public async Task DeleteBudgetAsync(int id, CancellationToken ct = default)
        {
            var budget = await _budgetsDb.Budgets
                .FirstOrDefaultAsync(budget => budget.Id == id && budget.UserId == _currentUser.UserId, ct);

            if (budget == null)
            {
                return;
            }

            if (budget.IsSystemGenerated)
            {
                throw new InvalidOperationException("This budget is managed by ZakaInsights and cannot be removed.");
            }

            var isComponent = await _budgetsDb.BudgetComponents
                .AsNoTracking()
                .AnyAsync(component => component.ChildBudgetId == budget.Id, ct);
            if (isComponent)
            {
                throw new InvalidOperationException("This budget is used by another budget and cannot be removed.");
            }

            _budgetsDb.Budgets.Remove(budget);
            await _budgetsDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetTransaction>> GetBudgetTransactionsAsync(int id, CancellationToken ct = default)
        {
            var budget = await _budgetsDb.Budgets
                .AsNoTracking()
                .Include(budget => budget.Rules)
                .Include(budget => budget.Components)
                    .ThenInclude(component => component.ChildBudget)
                .FirstOrDefaultAsync(budget => budget.Id == id && budget.UserId == _currentUser.UserId, ct);

            if (budget == null)
            {
                throw new InvalidOperationException("Budget not found.");
            }

            return await GetMatchingTransactionsAsync(budget, ct);
        }

        /// <inheritdoc />
        public async Task EnsureCategoryBudgetsRemainValidAsync(int categoryId, CancellationToken ct = default)
        {
            var affectedCategoryIds = await GetBudgetCategoryIdsAffectedByCategoryAsync(categoryId, ct);
            if (affectedCategoryIds.Count == 0)
            {
                return;
            }

            var budgets = await _budgetsDb.Budgets
                .AsNoTracking()
                .Include(budget => budget.Rules)
                .Include(budget => budget.Components)
                    .ThenInclude(component => component.ChildBudget)
                .Where(budget => budget.UserId == _currentUser.UserId)
                .Where(budget => !budget.IsSystemGenerated)
                .Where(budget => budget.SalaryId.HasValue && budget.SalaryMonth.HasValue)
                .Where(budget => budget.TransactionCategoryId.HasValue &&
                    affectedCategoryIds.Contains(budget.TransactionCategoryId.Value))
                .ToListAsync(ct);

            foreach (var budget in budgets)
            {
                await EnsureBudgetDoesNotOverlapExistingBudgetsAsync(
                    budget.Name,
                    await GetEffectiveRulesAsync(budget, ct),
                    await GetBudgetCategoryNameAsync(budget.TransactionCategoryId, ct) ??
                        budget.TransactionCategoryName,
                    await GetMatchingTransactionsAsync(budget, ct),
                    budget.SalaryId!.Value,
                    budget.SalaryMonth!.Value,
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
            await _budgetsDb.Budgets
                .Where(budget => budget.UserId == userId)
                .ExecuteDeleteAsync(ct);

            await _budgetsDb.BudgetSalaries
                .Where(salary => salary.UserId == userId)
                .ExecuteDeleteAsync(ct);
        }

        private async Task<IReadOnlyList<Budget>> MapBudgetsAsync(
            IReadOnlyCollection<BudgetEntity> budgets,
            CancellationToken ct)
        {
            var result = new List<Budget>();

            foreach (var budget in budgets)
            {
                var transactions = await GetMatchingTransactionsAsync(budget, ct);
                var components = await MapComponentsAsync(budget, ct);
                var spent = transactions.Sum(transaction => transaction.Amount);
                var allocatedAmount = budget.SalaryId.HasValue && budget.SalaryMonth.HasValue
                    ? await GetAllocatedSalaryAmountAsync(
                        budget.SalaryId.Value,
                        budget.SalaryMonth.Value,
                        budget.Id,
                        ct)
                    : 0m;
                var budgetAmount = budget.IsSystemGenerated && budget.Salary != null && !IsIncomeSystemBudget(budget)
                    ? Math.Max(0m, budget.Salary.Amount - allocatedAmount)
                    : budget.Amount;
                var parentComponent = budget.ParentComponents.FirstOrDefault(component => !component.IsExcluded);
                var parentBudget = parentComponent?.ParentBudget;
                var parentSpent = parentBudget == null
                    ? (decimal?)null
                    : await GetBudgetSpentAmountAsync(parentBudget.Id, budget.UserId, ct);

                result.Add(_mapper.Map<Budget>(new BudgetMappingSource(
                    budget,
                    budget.IsSystemGenerated ? GetSystemBudgetName(budget) : budget.Name,
                    budgetAmount,
                    budget.ParentComponents.Any(component => !component.IsExcluded),
                    parentComponent?.ParentBudgetId,
                    parentComponent?.ParentBudget?.Name,
                    parentBudget?.Amount,
                    parentSpent,
                    budget.SalaryId.HasValue && budget.SalaryMonth.HasValue
                        ? allocatedAmount + budgetAmount
                        : null,
                    budget.SalaryId.HasValue && budget.SalaryMonth.HasValue && budget.Salary != null
                        ? budget.Salary.Amount - allocatedAmount - budgetAmount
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

        private async Task<decimal> GetBudgetSpentAmountAsync(
            int budgetId,
            string userId,
            CancellationToken ct)
        {
            var budget = await _budgetsDb.Budgets
                .AsNoTracking()
                .Include(item => item.Rules)
                .Include(item => item.Components)
                    .ThenInclude(component => component.ChildBudget)
                .FirstOrDefaultAsync(
                    item => item.Id == budgetId &&
                        item.UserId == userId,
                    ct);

            if (budget == null)
            {
                return 0m;
            }

            var transactions = await GetMatchingTransactionsAsync(budget, ct);
            return transactions.Sum(transaction => transaction.Amount);
        }

        private async Task<IReadOnlyList<BudgetTransaction>> GetMatchingTransactionsAsync(
            BudgetEntity budget,
            CancellationToken ct)
        {
            var rules = GetDirectRules(budget);
            if (budget.IsSystemGenerated)
            {
                return IsIncomeSystemBudget(budget)
                    ? await GetUnallocatedIncomeTransactionsAsync(budget, ct)
                    : await GetUnbudgetedTransactionsAsync(budget, ct);
            }

            if (budget.Components.Count > 0)
            {
                var transactions = new HashSet<BudgetTransaction>();
                foreach (var component in budget.Components)
                {
                    var childBudget = component.ChildBudget ?? await _budgetsDb.Budgets
                        .AsNoTracking()
                        .Include(budget => budget.Components)
                            .ThenInclude(childComponent => childComponent.ChildBudget)
                        .FirstOrDefaultAsync(
                            child => child.Id == component.ChildBudgetId &&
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
                        .Where(rule => rule.BudgetId == childBudget.Id)
                        .ToListAsync(ct);

                    var componentTransactions = await GetMatchingTransactionsAsync(childBudget, ct);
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
                    foreach (var transaction in await GetTransactionsForBudgetSourcesAsync(budget, rules, ct))
                    {
                        transactions.Add(transaction);
                    }
                }

                foreach (var component in budget.Components.Where(component => component.IsExcluded))
                {
                    var childBudget = component.ChildBudget ?? await _budgetsDb.Budgets
                        .AsNoTracking()
                        .Include(budget => budget.Components)
                            .ThenInclude(childComponent => childComponent.ChildBudget)
                        .FirstOrDefaultAsync(
                            child => child.Id == component.ChildBudgetId &&
                                child.UserId == budget.UserId,
                            ct);

                    if (childBudget == null || childBudget.UserId != budget.UserId)
                    {
                        continue;
                    }

                    childBudget.Rules = await _budgetsDb.BudgetRules
                        .AsNoTracking()
                        .Where(rule => rule.BudgetId == childBudget.Id)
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

            return await GetTransactionsForBudgetSourcesAsync(budget, rules, ct);
        }

        private async Task<IReadOnlyList<BudgetTransaction>> GetProposedMatchingTransactionsAsync(
            int? transactionCategoryId,
            IReadOnlyList<CreateBudgetRuleRequest> rules,
            IReadOnlyCollection<ValidatedBudgetComponent> components,
            DateTime? fromDate,
            DateTime? toDate,
            CancellationToken ct)
        {
            var budget = new BudgetEntity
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
                    ChildBudgetId = component.Budget.Id,
                    ChildBudget = component.Budget,
                    IsExcluded = component.IsExcluded
                });
            }

            return await GetMatchingTransactionsAsync(budget, ct);
        }

        private async Task<IReadOnlyList<BudgetTransaction>> GetTransactionsForBudgetSourcesAsync(
            BudgetEntity budget,
            IReadOnlyList<BudgetRuleEntity> directRules,
            CancellationToken ct)
        {
            if (!budget.TransactionCategoryId.HasValue)
            {
                return await GetTransactionsForRulesAsync(
                    directRules,
                    budget.FromDate,
                    budget.ToDate,
                    ct);
            }

            var transactions = new HashSet<BudgetTransaction>();
            foreach (var transaction in await GetTransactionsForCategoryAsync(
                budget.TransactionCategoryId.Value,
                budget.FromDate,
                budget.ToDate,
                ct))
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
                    ct))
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
            CancellationToken ct)
        {
            var result = await _transactionCategorizationService.QueryTransactionsAsync(
                categoryId,
                new ZInTransactionFilter
                {
                    FromDate = fromDate,
                    ToDate = toDate
                },
                ct);

            return result.Transactions
                .Select(transaction => new BudgetTransaction(
                    transaction.Provider,
                    transaction.Date,
                    transaction.Description,
                    transaction.Category,
                    Math.Abs(transaction.MoneyOut ?? 0m) + Math.Abs(transaction.Fee ?? 0m),
                    transaction.AccountNumber,
                    false))
                .Where(transaction => transaction.Amount > 0m)
                .ToList();
        }

        private async Task<IReadOnlyList<BudgetTransaction>> GetTransactionsForRulesAsync(
            IReadOnlyList<BudgetRuleEntity> rules,
            DateTime? fromDate,
            DateTime? toDate,
            CancellationToken ct)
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

                transactions.AddRange(capitecTransactions.Select(transaction => new BudgetTransaction(
                    FinancialProviders.CapitecName,
                    transaction.Date,
                    transaction.Description,
                    transaction.Classification,
                    Math.Abs(transaction.MoneyOut ?? 0m) + Math.Abs(transaction.Fee ?? 0m))));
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

                transactions.AddRange(discoveryTransactions.Select(transaction => new BudgetTransaction(
                    FinancialProviders.DiscoveryName,
                    transaction.Date,
                    transaction.Details,
                    transaction.Type,
                    Math.Abs(transaction.Amount))));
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
            BudgetEntity budget,
            CancellationToken ct)
        {
            var allTransactions = await GetUnallocatedCandidateTransactionsAsync(
                    budget.FromDate,
                    budget.ToDate,
                    includeMoneyIn: false,
                    ct);

            var allocatedTransactions = new HashSet<BudgetTransactionAllocationKey>();
            if (budget.SalaryId.HasValue && budget.SalaryMonth.HasValue)
            {
                var siblingBudgets = await _budgetsDb.Budgets
                    .AsNoTracking()
                    .Include(item => item.Rules)
                    .Include(item => item.Components)
                        .ThenInclude(component => component.ChildBudget)
                    .Where(item => item.UserId == budget.UserId)
                    .Where(item => item.SalaryId == budget.SalaryId)
                    .Where(item => item.SalaryMonth == budget.SalaryMonth)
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
            BudgetEntity budget,
            CancellationToken ct)
        {
            return await GetUnallocatedCandidateTransactionsAsync(
                budget.FromDate,
                budget.ToDate,
                includeMoneyIn: true,
                ct);
        }

        private async Task<IReadOnlyList<BudgetTransaction>> GetUnallocatedCandidateTransactionsAsync(
            DateTime? fromDate,
            DateTime? toDate,
            bool includeMoneyIn,
            CancellationToken ct)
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
                    ToDate = toDate
                },
                ct);

            var capitecBudgetTransactions = capitecTransactions
                .Select(transaction => new BudgetTransactionCandidate(
                    new BudgetTransaction(
                        FinancialProviders.CapitecName,
                        transaction.Date,
                        transaction.Description,
                        transaction.Classification,
                        Math.Abs(transaction.MoneyIn ?? transaction.MoneyOut ?? 0m) + Math.Abs(transaction.Fee ?? 0m),
                        transaction.AccountNumber,
                        transaction.MoneyIn.HasValue && transaction.MoneyIn.Value != 0m),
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
                    ToDate = toDate
                },
                ct);

            var discoveryBudgetTransactions = discoveryTransactions
                .Select(transaction => new BudgetTransactionCandidate(
                    new BudgetTransaction(
                        FinancialProviders.DiscoveryName,
                        transaction.Date,
                        transaction.Details,
                        transaction.Type,
                        Math.Abs(transaction.Amount),
                        transaction.AccountNumber,
                        transaction.IsCredit),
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

            var matchedCrossBankIndexes = crossBankTransferMatchingEnabled
                ? CrossBankTransferMatcher.FindMatchedIndexes(
                    crossBankCandidates
                        .Select(candidate => candidate.QueryTransaction)
                        .ToList())
                : new HashSet<int>();

            transactions.AddRange(crossBankCandidates
                .Where((_, index) => !matchedCrossBankIndexes.Contains(index))
                .Select(candidate => candidate.BudgetTransaction)
                .Where(transaction => transaction.IsMoneyIn == includeMoneyIn));

            return transactions
                .Where(transaction => transaction.Amount > 0m)
                .OrderByDescending(transaction => transaction.Date)
                .ThenBy(transaction => transaction.Description)
                .ToList();
        }

        private async Task<IReadOnlyList<BudgetRuleEntity>> GetEffectiveRulesAsync(
            BudgetEntity budget,
            CancellationToken ct)
        {
            var rules = budget.Rules
                .Select(rule => new BudgetRuleEntity
                {
                    Id = rule.Id,
                    UserId = rule.UserId,
                    BudgetId = rule.BudgetId,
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

        private static IReadOnlyList<BudgetRuleEntity> GetDirectRules(BudgetEntity budget)
        {
            return budget.Rules
                .Select(rule => new BudgetRuleEntity
                {
                    Id = rule.Id,
                    UserId = rule.UserId,
                    BudgetId = rule.BudgetId,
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
                ContainsWholeTerm(transaction.Description, rule.DescriptionValue.Trim());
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
            int salaryId,
            DateTime salaryMonth,
            DateTime? fromDate,
            DateTime? toDate,
            int? transactionCategoryId,
            IReadOnlyList<CreateBudgetRuleRequest> rules,
            IReadOnlyList<int> componentBudgetIds,
            IReadOnlyList<int> excludedComponentBudgetIds)
        {
            componentBudgetIds ??= [];
            excludedComponentBudgetIds ??= [];

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidOperationException("Budget name is required.");
            }

            if (amount <= 0m)
            {
                throw new InvalidOperationException("Budget amount must be greater than zero.");
            }

            if (salaryId <= 0)
            {
                throw new InvalidOperationException("Choose the salary month that funds this budget.");
            }

            if (salaryMonth == default)
            {
                throw new InvalidOperationException("Choose the salary month that funds this budget.");
            }

            if (!fromDate.HasValue || !toDate.HasValue)
            {
                throw new InvalidOperationException("Budget start and end dates are required.");
            }

            if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
            {
                throw new InvalidOperationException("Budget start date cannot be after the end date.");
            }

            if (componentBudgetIds.Intersect(excludedComponentBudgetIds).Any())
            {
                throw new InvalidOperationException("A budget cannot include and exclude the same budget.");
            }

            if (!transactionCategoryId.HasValue &&
                rules.Count == 0 &&
                componentBudgetIds.Count == 0 &&
                excludedComponentBudgetIds.Count == 0)
            {
                throw new InvalidOperationException("Choose a category, add at least one budget rule, or select one or more budgets.");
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
            IReadOnlyList<int>? excludedComponentBudgetIds,
            decimal parentAmount,
            int salaryId,
            DateTime salaryMonth,
            DateTime? fromDate,
            DateTime? toDate,
            int? parentBudgetId,
            CancellationToken ct)
        {
            componentBudgetIds ??= [];
            excludedComponentBudgetIds ??= [];

            if (componentBudgetIds.Count == 0 && excludedComponentBudgetIds.Count == 0)
            {
                return [];
            }

            var includedIds = componentBudgetIds
                .Distinct()
                .ToList();
            var excludedIds = excludedComponentBudgetIds
                .Distinct()
                .ToList();
            if (includedIds.Intersect(excludedIds).Any())
            {
                throw new InvalidOperationException("A budget cannot include and exclude the same budget.");
            }

            var distinctIds = includedIds
                .Concat(excludedIds)
                .Distinct()
                .ToList();
            if (parentBudgetId.HasValue && distinctIds.Contains(parentBudgetId.Value))
            {
                throw new InvalidOperationException("A budget cannot be based on itself.");
            }

            var month = AsUtcMonth(salaryMonth);
            var components = await _budgetsDb.Budgets
                .AsNoTracking()
                .Include(budget => budget.Components)
                .Include(budget => budget.ParentComponents)
                .Where(budget => budget.UserId == _currentUser.UserId)
                .Where(budget => distinctIds.Contains(budget.Id))
                .ToListAsync(ct);

            if (components.Count != distinctIds.Count)
            {
                throw new InvalidOperationException("One or more selected budgets could not be found.");
            }

            if (components.Any(budget => budget.IsSystemGenerated))
            {
                throw new InvalidOperationException("System budgets cannot be used to build another budget.");
            }

            if (components.Any(budget => budget.Components.Any(component => !component.IsExcluded)))
            {
                throw new InvalidOperationException("A budget that is already based on other budgets cannot be used as a component.");
            }

            if (components
                .Where(budget => includedIds.Contains(budget.Id))
                .Any(budget => budget.ParentComponents
                    .Where(component => !component.IsExcluded)
                    .Any(component => !parentBudgetId.HasValue || component.ParentBudgetId != parentBudgetId.Value)))
            {
                throw new InvalidOperationException("One or more selected budgets already belong to another budget.");
            }

            if (components.Any(budget => budget.SalaryId != salaryId || budget.SalaryMonth != month))
            {
                throw new InvalidOperationException("Selected budgets must use the same salary month as the parent budget.");
            }

            var normalizedFromDate = AsUtcDate(fromDate)!.Value;
            var normalizedToDate = AsUtcDate(toDate)!.Value;
            if (components.Any(budget => budget.FromDate!.Value.Date < normalizedFromDate.Date ||
                    budget.ToDate!.Value.Date > normalizedToDate.Date))
            {
                throw new InvalidOperationException("Selected budgets must fall within the parent budget period.");
            }

            var componentTotal = components
                .Where(budget => includedIds.Contains(budget.Id))
                .Sum(budget => budget.Amount);
            if (componentTotal > parentAmount)
            {
                throw new InvalidOperationException("Selected budgets cannot exceed the parent budget amount.");
            }

            return components
                .Select(budget => new ValidatedBudgetComponent(
                    budget,
                    excludedIds.Contains(budget.Id)))
                .ToList();
        }

        private async Task<IReadOnlyList<BudgetComponent>> MapComponentsAsync(
            BudgetEntity budget,
            CancellationToken ct)
        {
            if (budget.Components.Count == 0)
            {
                return [];
            }

            var result = new List<BudgetComponent>();
            foreach (var component in budget.Components.OrderBy(component => component.ChildBudget.Name))
            {
                component.ChildBudget.Rules = await _budgetsDb.BudgetRules
                    .AsNoTracking()
                    .Where(rule => rule.BudgetId == component.ChildBudget.Id)
                    .ToListAsync(ct);
                var transactions = await GetMatchingTransactionsAsync(component.ChildBudget, ct);
                result.Add(_mapper.Map<BudgetComponent>(new BudgetComponentMappingSource(
                    component.ChildBudget,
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
            var usedCategoryIds = await _budgetsDb.Budgets
                .AsNoTracking()
                .Where(budget => budget.UserId == _currentUser.UserId)
                .Where(budget => budget.TransactionCategoryId.HasValue)
                .Select(budget => budget.TransactionCategoryId!.Value)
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
            int salaryId,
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
            var existingBudgets = await _budgetsDb.Budgets
                .AsNoTracking()
                .Include(budget => budget.Rules)
                .Include(budget => budget.Components)
                    .ThenInclude(component => component.ChildBudget)
                .Where(budget => budget.UserId == _currentUser.UserId)
                .Where(budget => budget.SalaryId == salaryId)
                .Where(budget => budget.SalaryMonth == month)
                .Where(budget => !budget.IsSystemGenerated)
                .Where(budget => budget.Components.Count == 0)
                .Where(budget => !excludeBudgetId.HasValue || budget.Id != excludeBudgetId.Value)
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
            BudgetEntity budget,
            decimal amount,
            int salaryId,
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

            var parent = parentComponent.ParentBudget;
            var month = AsUtcMonth(salaryMonth);
            if (parent.SalaryId != salaryId || parent.SalaryMonth != month)
            {
                throw new InvalidOperationException("A component budget must stay in the same salary month as its parent budget.");
            }

            var normalizedFromDate = AsUtcDate(fromDate)!.Value;
            var normalizedToDate = AsUtcDate(toDate)!.Value;
            if (normalizedFromDate.Date < parent.FromDate!.Value.Date ||
                normalizedToDate.Date > parent.ToDate!.Value.Date)
            {
                throw new InvalidOperationException("A component budget must stay within its parent budget period.");
            }

            var siblingAmounts = await _budgetsDb.BudgetComponents
                .AsNoTracking()
                .Where(component => component.ParentBudgetId == parent.Id)
                .Where(component => !component.IsExcluded)
                .Where(component => component.ChildBudgetId != budget.Id)
                .Select(component => component.ChildBudget.Amount)
                .ToListAsync(ct);
            var siblingTotal = siblingAmounts.Sum();

            if (siblingTotal + amount > parent.Amount)
            {
                throw new InvalidOperationException("Component budgets cannot exceed the parent budget amount.");
            }
        }

        private async Task<IReadOnlyList<BudgetSalary>> MapSalariesAsync(
            IReadOnlyCollection<BudgetSalaryEntity> salaries,
            CancellationToken ct)
        {
            var result = new List<BudgetSalary>();

            foreach (var salary in salaries)
            {
                for (var month = salary.FromMonth; month <= salary.ToMonth; month = month.AddMonths(1))
                {
                    var period = GetSalaryPeriod(month, salary.PayDay);
                    var normalizedMonth = AsUtcMonth(month);
                    var userAllocated = await GetAllocatedSalaryAmountAsync(salary.Id, month, null, ct);
                    var hasSystemBudget = salary.IsCommitted &&
                        await _budgetsDb.Budgets
                            .AsNoTracking()
                            .AnyAsync(
                                budget => budget.UserId == salary.UserId &&
                                    budget.SalaryId == salary.Id &&
                                    budget.SalaryMonth == normalizedMonth &&
                                    budget.IsSystemGenerated,
                                ct);
                    var systemAllocated = hasSystemBudget
                        ? Math.Max(0m, salary.Amount - userAllocated)
                        : 0m;
                    result.Add(_mapper.Map<BudgetSalary>(new BudgetSalaryMappingSource(
                        salary,
                        month,
                        period.Start,
                        period.End,
                        userAllocated + systemAllocated,
                        salary.Amount - userAllocated,
                        await GetBudgetCountForSalaryMonthAsync(salary.Id, month, ct))));
                }
            }

            return result
                .OrderByDescending(salary => salary.Month)
                .ThenByDescending(salary => salary.Id)
                .ToList();
        }

        private static (DateTime FromMonth, DateTime ToMonth) ValidateSalaryRequest(
            decimal amount,
            int payDay,
            DateTime fromMonthValue,
            DateTime toMonthValue)
        {
            var fromMonth = AsUtcMonth(fromMonthValue);
            var toMonth = AsUtcMonth(toMonthValue);

            if (amount <= 0m)
            {
                throw new InvalidOperationException("Salary amount must be greater than zero.");
            }

            if (payDay is < 1 or > 31)
            {
                throw new InvalidOperationException("Pay day must be a valid day of the month.");
            }

            if (fromMonth > toMonth)
            {
                throw new InvalidOperationException("Salary start month cannot be after the end month.");
            }

            return (fromMonth, toMonth);
        }

        private async Task EnsureSalaryMonthsAreAvailableAsync(
            DateTime fromMonth,
            DateTime toMonth,
            int? excludeSalaryId,
            CancellationToken ct)
        {
            var hasOverlap = await _budgetsDb.BudgetSalaries
                .AsNoTracking()
                .Where(salary => salary.UserId == _currentUser.UserId)
                .Where(salary => !excludeSalaryId.HasValue || salary.Id != excludeSalaryId.Value)
                .AnyAsync(
                    salary => salary.FromMonth <= toMonth &&
                        salary.ToMonth >= fromMonth,
                    ct);

            if (hasOverlap)
            {
                throw new InvalidOperationException(
                    "A salary is already set for one or more selected months. Edit the existing salary instead.");
            }
        }

        private async Task EnsureSalaryCanBeUpdatedAsync(
            int salaryId,
            CancellationToken ct)
        {
            var hasBudgetAllocations = await _budgetsDb.Budgets
                .AsNoTracking()
                .Where(budget => budget.UserId == _currentUser.UserId)
                .Where(budget => budget.SalaryId == salaryId)
                .AnyAsync(ct);

            if (hasBudgetAllocations)
            {
                throw new InvalidOperationException(
                    "This salary has already been confirmed and can no longer be changed.");
            }
        }

        private async Task EnsureStartedBudgetPeriodsAsync(CancellationToken ct)
        {
            var today = GetCurrentBudgetDate();
            var createdPeriods = new List<CreatedBudgetPeriod>();
            var salaries = await _budgetsDb.BudgetSalaries
                .Where(salary => salary.UserId == _currentUser.UserId && salary.IsCommitted)
                .OrderBy(salary => salary.FromMonth)
                .ToListAsync(ct);

            foreach (var salary in salaries)
            {
                var createdPeriod = await CreateStartedBudgetPeriodsAsync(salary, today, ct);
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
            var salaries = await _budgetsDb.BudgetSalaries
                .Where(salary => salary.IsCommitted)
                .OrderBy(salary => salary.UserId)
                .ThenBy(salary => salary.FromMonth)
                .ToListAsync(ct);

            foreach (var salary in salaries)
            {
                if (GetActiveBudgetMonth(salary, today).HasValue)
                {
                    activeSalaryPeriodExists = true;
                }

                var createdPeriod = await CreateStartedBudgetPeriodsAsync(salary, today, ct);
                if (createdPeriod != null)
                {
                    createdPeriods.Add(createdPeriod);
                }
            }

            await _budgetsDb.SaveChangesAsync(ct);

            return new BudgetPeriodCreationResult(createdPeriods, activeSalaryPeriodExists);
        }

        private async Task<CreatedBudgetPeriod?> CreateStartedBudgetPeriodsAsync(
            BudgetSalaryEntity salary,
            DateTime today,
            CancellationToken ct)
        {
            var activeMonth = GetActiveBudgetMonth(salary, today);
            if (!activeMonth.HasValue)
            {
                return null;
            }

            var unallocatedSystemBudgetCreated = await CreateSystemBudgetAsync(salary, activeMonth.Value, SystemBudgetName, "budget", ct);
            await CreateSystemBudgetAsync(salary, activeMonth.Value, IncomeSystemBudgetName, "income", ct);

            if (!unallocatedSystemBudgetCreated)
            {
                return null;
            }

            var recurringBudgetCount = await CreateRecurringBudgetsAsync(salary, activeMonth.Value, ct);
            var period = GetSalaryPeriod(AsUtcMonth(activeMonth.Value), salary.PayDay);
            return new CreatedBudgetPeriod(
                salary.UserId,
                AsUtcMonth(activeMonth.Value),
                period.Start,
                period.End,
                1 + recurringBudgetCount);
        }

        private async Task<bool> CreateSystemBudgetAsync(
            BudgetSalaryEntity salary,
            DateTime salaryMonth,
            string name,
            string icon,
            CancellationToken ct)
        {
            var normalizedMonth = AsUtcMonth(salaryMonth);
            var period = GetSalaryPeriod(normalizedMonth, salary.PayDay);
            var exists = await _budgetsDb.Budgets
                .AsNoTracking()
                .AnyAsync(
                    budget => budget.UserId == salary.UserId &&
                        budget.SalaryId == salary.Id &&
                        budget.SalaryMonth == normalizedMonth &&
                        budget.IsSystemGenerated &&
                        (name == IncomeSystemBudgetName
                            ? budget.Name == IncomeSystemBudgetName
                            : budget.Name != IncomeSystemBudgetName),
                    ct);

            if (exists)
            {
                return false;
            }

            _budgetsDb.Budgets.Add(new BudgetEntity
            {
                UserId = salary.UserId,
                Name = name,
                Icon = icon,
                Amount = 0m,
                IsSystemGenerated = true,
                SalaryId = salary.Id,
                Salary = salary,
                SalaryMonth = normalizedMonth,
                FromDate = period.Start,
                ToDate = period.End,
                CreatedAtUtc = DateTime.UtcNow
            });

            return true;
        }

        private static bool IsIncomeSystemBudget(BudgetEntity budget)
        {
            return budget.IsSystemGenerated &&
                string.Equals(budget.Name, IncomeSystemBudgetName, StringComparison.OrdinalIgnoreCase);
        }

        private static string GetSystemBudgetName(BudgetEntity budget)
        {
            if (IsIncomeSystemBudget(budget))
            {
                return IncomeSystemBudgetName;
            }

            return SystemBudgetName;
        }

        private async Task<int> CreateRecurringBudgetsAsync(
            BudgetSalaryEntity salary,
            DateTime salaryMonth,
            CancellationToken ct)
        {
            var targetMonth = AsUtcMonth(salaryMonth);
            var sourceMonth = targetMonth.AddMonths(-1);
            var targetPeriod = GetSalaryPeriod(targetMonth, salary.PayDay);
            var sourcePeriod = GetSalaryPeriod(sourceMonth, salary.PayDay);

            var sourceBudgets = await _budgetsDb.Budgets
                .Include(budget => budget.Rules)
                .Include(budget => budget.Components)
                .AsSplitQuery()
                .Where(budget => budget.UserId == salary.UserId &&
                    budget.SalaryMonth == sourceMonth &&
                    budget.IsRecurring &&
                    !budget.IsSystemGenerated)
                .OrderBy(budget => budget.ParentComponents.Count)
                .ThenBy(budget => budget.Name)
                .ToListAsync(ct);

            if (sourceBudgets.Count == 0)
            {
                return 0;
            }

            var targetBudgets = await _budgetsDb.Budgets
                .Include(budget => budget.Components)
                .Where(budget => budget.UserId == salary.UserId &&
                    budget.SalaryId == salary.Id &&
                    budget.SalaryMonth == targetMonth &&
                    !budget.IsSystemGenerated)
                .ToListAsync(ct);

            var targetByName = targetBudgets
                .GroupBy(budget => budget.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
            var copiedBySourceId = new Dictionary<int, BudgetEntity>();
            var copiedBudgetCount = 0;

            foreach (var sourceBudget in sourceBudgets)
            {
                if (targetByName.TryGetValue(sourceBudget.Name, out var existingBudget))
                {
                    copiedBySourceId[sourceBudget.Id] = existingBudget;
                    continue;
                }

                var shiftedDates = ShiftBudgetDateRange(
                    sourceBudget,
                    sourcePeriod,
                    targetPeriod);
                var copiedBudget = new BudgetEntity
                {
                    UserId = salary.UserId,
                    Name = sourceBudget.Name,
                    Icon = NormalizeBudgetIcon(sourceBudget.Icon),
                    Amount = sourceBudget.Amount,
                    IsRecurring = sourceBudget.IsRecurring,
                    SalaryId = salary.Id,
                    Salary = salary,
                    SalaryMonth = targetMonth,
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
                        UserId = salary.UserId,
                        Provider = rule.Provider,
                        Category = rule.Category,
                        DescriptionValue = rule.DescriptionValue,
                        DescriptionMatchType = rule.DescriptionMatchType,
                        IsExcluded = rule.IsExcluded,
                        Name = rule.Name
                    });
                }

                _budgetsDb.Budgets.Add(copiedBudget);
                copiedBySourceId[sourceBudget.Id] = copiedBudget;
                targetByName[copiedBudget.Name] = copiedBudget;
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
                    if (!copiedBySourceId.TryGetValue(sourceComponent.ChildBudgetId, out var copiedChildBudget) ||
                        copiedBudget.Components.Any(component => component.ChildBudgetId == copiedChildBudget.Id))
                    {
                        continue;
                    }

                    copiedBudget.Components.Add(new BudgetComponentEntity
                    {
                        UserId = salary.UserId,
                        ChildBudgetId = copiedChildBudget.Id,
                        ChildBudget = copiedChildBudget,
                        IsExcluded = sourceComponent.IsExcluded
                    });
                }
            }

            return copiedBudgetCount;
        }

        private static DateTime? GetActiveBudgetMonth(BudgetSalaryEntity salary, DateTime today)
        {
            for (var month = salary.FromMonth; month <= salary.ToMonth; month = month.AddMonths(1))
            {
                var normalizedMonth = AsUtcMonth(month);
                var period = GetSalaryPeriod(normalizedMonth, salary.PayDay);
                if (period.Start.Date <= today.Date && today.Date <= period.End.Date)
                {
                    return normalizedMonth;
                }
            }

            return null;
        }

        private static (DateTime? FromDate, DateTime? ToDate) ShiftBudgetDateRange(
            BudgetEntity sourceBudget,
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

        private async Task<BudgetSalaryEntity> ValidateSalaryAllocationAsync(
            int salaryId,
            DateTime salaryMonth,
            decimal amount,
            DateTime? fromDate,
            DateTime? toDate,
            int? excludeBudgetId,
            CancellationToken ct)
        {
            var month = AsUtcMonth(salaryMonth);
            var salary = await _budgetsDb.BudgetSalaries
                .FirstOrDefaultAsync(
                    item => item.Id == salaryId &&
                        item.UserId == _currentUser.UserId,
                    ct);

            if (salary == null)
            {
                throw new InvalidOperationException("Salary month not found.");
            }

            if (month < salary.FromMonth || month > salary.ToMonth)
            {
                throw new InvalidOperationException("Budget salary month is outside the salary date range.");
            }

            if (!salary.IsCommitted)
            {
                throw new InvalidOperationException("Confirm the salary before creating budgets for it.");
            }

            var period = GetSalaryPeriod(month, salary.PayDay);
            var today = GetCurrentBudgetDate();
            if (today.Date < period.Start.Date || today.Date > period.End.Date)
            {
                throw new InvalidOperationException(
                    $"Budgets can only be created for the active salary period ({period.Start:dd MMM yyyy} - {period.End:dd MMM yyyy}).");
            }

            if (fromDate!.Value.Date < period.Start.Date || toDate!.Value.Date > period.End.Date)
            {
                throw new InvalidOperationException(
                    $"Budget period must fall within the selected salary period ({period.Start:dd MMM yyyy} - {period.End:dd MMM yyyy}).");
            }

            var allocated = await GetAllocatedSalaryAmountAsync(salary.Id, month, excludeBudgetId, ct);
            var available = salary.Amount - allocated;

            if (amount > available)
            {
                throw new InvalidOperationException(
                    $"Only {available:C} is available from the selected salary month.");
            }

            return salary;
        }

        private async Task<decimal> GetAllocatedSalaryAmountAsync(
            int salaryId,
            DateTime salaryMonth,
            int? excludeBudgetId,
            CancellationToken ct)
        {
            var month = AsUtcMonth(salaryMonth);
            var allocatedAmounts = await _budgetsDb.Budgets
                .AsNoTracking()
                .Where(budget => budget.UserId == _currentUser.UserId)
                .Where(budget => budget.SalaryId == salaryId)
                .Where(budget => budget.SalaryMonth == month)
                .Where(budget => !budget.IsSystemGenerated)
                .Where(budget => !budget.ParentComponents.Any())
                .Where(budget => !excludeBudgetId.HasValue || budget.Id != excludeBudgetId.Value)
                .Select(budget => budget.Amount)
                .ToListAsync(ct);

            return allocatedAmounts.Sum();
        }

        private async Task<int> GetBudgetCountForSalaryMonthAsync(
            int salaryId,
            DateTime salaryMonth,
            CancellationToken ct)
        {
            var month = AsUtcMonth(salaryMonth);
            return await _budgetsDb.Budgets
                .AsNoTracking()
                .Where(budget => budget.UserId == _currentUser.UserId)
                .Where(budget => budget.SalaryId == salaryId)
                .Where(budget => budget.SalaryMonth == month)
                .Where(budget => !budget.IsSystemGenerated)
                .Where(budget => !budget.ParentComponents.Any())
                .CountAsync(ct);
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
                EntityDescriptionMatchType.NotContains => !ContainsWholeTerm(description, value),
                _ => ContainsWholeTerm(description, value)
            };
        }

        private static bool ContainsWholeTerm(string description, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return true;
            }

            return Regex.IsMatch(
                description,
                $@"(?<![A-Za-z0-9]){Regex.Escape(value.Trim())}(?![A-Za-z0-9])",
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

        private static (DateTime Start, DateTime End) GetSalaryPeriod(DateTime salaryMonth, int payDay)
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

        private sealed record ValidatedBudgetComponent(BudgetEntity Budget, bool IsExcluded);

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
