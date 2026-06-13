using System.Transactions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Budgets.Context;
using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Banking.Discovery;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.DTOs.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using BudgetEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.Budget;
using BudgetRuleEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetRule;
using BudgetSalaryEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetSalary;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class BudgetService : IBudgetService
    {
        private const string CapitecProvider = "Capitec";
        private const string DiscoveryProvider = "Discovery";

        private readonly BudgetsDbContext _budgetsDb;
        private readonly CategorizationDbContext _categorizationDb;
        private readonly ICapitecBankService _capitecBankService;
        private readonly IDiscoveryBankService _discoveryBankService;
        private readonly ICurrentUserContext _currentUser;
        private readonly ILogger<BudgetService> _logger;

        public BudgetService(
            BudgetsDbContext budgetsDb,
            CategorizationDbContext categorizationDb,
            ICapitecBankService capitecBankService,
            IDiscoveryBankService discoveryBankService,
            ICurrentUserContext currentUser,
            ILogger<BudgetService> logger)
        {
            _budgetsDb = budgetsDb;
            _categorizationDb = categorizationDb;
            _capitecBankService = capitecBankService;
            _discoveryBankService = discoveryBankService;
            _currentUser = currentUser;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<Budget>> GetBudgetsAsync(CancellationToken ct = default)
        {
            var budgets = await _budgetsDb.Budgets
                .AsNoTracking()
                .Include(budget => budget.Salary)
                .Include(budget => budget.Rules)
                .Where(budget => budget.UserId == _currentUser.UserId)
                .OrderBy(budget => budget.Name)
                .ToListAsync(ct);

            return await ToBudgetDtosAsync(budgets, ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetSalary>> GetSalariesAsync(CancellationToken ct = default)
        {
            var salaries = await _budgetsDb.BudgetSalaries
                .AsNoTracking()
                .Where(salary => salary.UserId == _currentUser.UserId)
                .OrderByDescending(salary => salary.FromMonth)
                .ToListAsync(ct);

            return await ToSalaryDtosAsync(salaries, ct);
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
            await EnsureSalaryMonthsAreAvailableAsync(fromMonth, toMonth, null, ct);

            var salary = new BudgetSalaryEntity
            {
                UserId = _currentUser.UserId,
                Amount = request.Amount,
                PayDay = request.PayDay,
                FromMonth = fromMonth,
                ToMonth = toMonth,
                CreatedAtUtc = DateTime.UtcNow
            };

            _budgetsDb.BudgetSalaries.Add(salary);
            await _budgetsDb.SaveChangesAsync(ct);

            return await ToSalaryDtosAsync(new[] { salary }, ct);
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

            return await ToSalaryDtosAsync(new[] { salary }, ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetRuleOptions>> GetRuleOptionsAsync(CancellationToken ct = default)
        {
            var capitecTransactions = await _capitecBankService.GetTransactionsAsync(new CapitecBankTransactionFilter(), ct);
            var discoveryTransactions = await _discoveryBankService.GetTransactionsAsync(new DiscoveryBankTransactionFilter(), ct);

            return
            [
                new BudgetRuleOptions(
                    CapitecProvider,
                    capitecTransactions
                        .Select(transaction => transaction.Classification)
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
                    DiscoveryProvider,
                    discoveryTransactions
                        .Select(transaction => transaction.Type)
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
                request.Rules);
            var category = await GetBudgetCategoryAsync(request.TransactionCategoryId, ct);
            var salary = await ValidateSalaryAllocationAsync(
                request.SalaryId,
                request.SalaryMonth,
                request.Amount,
                request.FromDate,
                request.ToDate,
                null,
                ct);

            var budget = new BudgetEntity
            {
                UserId = _currentUser.UserId,
                Name = request.Name.Trim(),
                Amount = request.Amount,
                SalaryId = salary.Id,
                Salary = salary,
                SalaryMonth = AsUtcMonth(request.SalaryMonth),
                FromDate = AsUtcDate(request.FromDate),
                ToDate = AsUtcDate(request.ToDate),
                TransactionCategoryId = category?.Id,
                TransactionCategoryName = category?.Name,
                CreatedAtUtc = DateTime.UtcNow
            };

            foreach (var rule in request.TransactionCategoryId.HasValue
                ? []
                : request.Rules.Select(ToRuleEntity))
            {
                rule.UserId = _currentUser.UserId;
                budget.Rules.Add(rule);
            }

            _budgetsDb.Budgets.Add(budget);
            await _budgetsDb.SaveChangesAsync(ct);

            return (await ToBudgetDtosAsync(new[] { budget }, ct)).Single();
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
                request.Rules);
            var category = await GetBudgetCategoryAsync(request.TransactionCategoryId, ct);
            var salary = await ValidateSalaryAllocationAsync(
                request.SalaryId,
                request.SalaryMonth,
                request.Amount,
                request.FromDate,
                request.ToDate,
                id,
                ct);

            var budget = await _budgetsDb.Budgets
                .Include(budget => budget.Rules)
                .FirstOrDefaultAsync(budget => budget.Id == id && budget.UserId == _currentUser.UserId, ct);

            if (budget == null)
            {
                throw new InvalidOperationException("Budget not found.");
            }

            budget.Name = request.Name.Trim();
            budget.Amount = request.Amount;
            budget.SalaryId = salary.Id;
            budget.Salary = salary;
            budget.SalaryMonth = AsUtcMonth(request.SalaryMonth);
            budget.FromDate = AsUtcDate(request.FromDate);
            budget.ToDate = AsUtcDate(request.ToDate);
            budget.TransactionCategoryId = category?.Id;
            budget.TransactionCategoryName = category?.Name;

            _budgetsDb.BudgetRules.RemoveRange(budget.Rules);
            budget.Rules.Clear();

            foreach (var rule in request.TransactionCategoryId.HasValue
                ? []
                : request.Rules.Select(ToRuleEntity))
            {
                rule.UserId = _currentUser.UserId;
                budget.Rules.Add(rule);
            }

            await _budgetsDb.SaveChangesAsync(ct);

            return (await ToBudgetDtosAsync(new[] { budget }, ct)).Single();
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

            _budgetsDb.Budgets.Remove(budget);
            await _budgetsDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetTransaction>> GetBudgetTransactionsAsync(int id, CancellationToken ct = default)
        {
            var budget = await _budgetsDb.Budgets
                .AsNoTracking()
                .Include(budget => budget.Rules)
                .FirstOrDefaultAsync(budget => budget.Id == id && budget.UserId == _currentUser.UserId, ct);

            if (budget == null)
            {
                throw new InvalidOperationException("Budget not found.");
            }

            return await GetMatchingTransactionsAsync(budget, ct);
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

        private async Task<IReadOnlyList<Budget>> ToBudgetDtosAsync(
            IReadOnlyCollection<BudgetEntity> budgets,
            CancellationToken ct)
        {
            var result = new List<Budget>();

            foreach (var budget in budgets)
            {
                var transactions = await GetMatchingTransactionsAsync(budget, ct);
                var rules = await GetEffectiveRulesAsync(budget, ct);
                var spent = transactions.Sum(transaction => transaction.Amount);

                result.Add(new Budget(
                    budget.Id,
                    budget.Name,
                    budget.Amount,
                    budget.SalaryId,
                    budget.SalaryMonth,
                    budget.Salary?.Amount,
                    budget.SalaryId.HasValue && budget.SalaryMonth.HasValue
                        ? await GetAllocatedSalaryAmountAsync(
                            budget.SalaryId.Value,
                            budget.SalaryMonth.Value,
                            budget.Id,
                            ct) + budget.Amount
                        : null,
                    budget.SalaryId.HasValue && budget.SalaryMonth.HasValue && budget.Salary != null
                        ? budget.Salary.Amount - await GetAllocatedSalaryAmountAsync(
                            budget.SalaryId.Value,
                            budget.SalaryMonth.Value,
                            budget.Id,
                            ct) - budget.Amount
                        : null,
                    budget.FromDate,
                    budget.ToDate,
                    spent,
                    budget.Amount - spent,
                    transactions.Count,
                    budget.CreatedAtUtc,
                    budget.TransactionCategoryId,
                    budget.TransactionCategoryName,
                    rules.Select(rule => new BudgetRule(
                            rule.Id,
                            rule.Provider,
                            rule.Category,
                            rule.DescriptionContains))
                        .ToList()));
            }

            return result;
        }

        private async Task<IReadOnlyList<BudgetTransaction>> GetMatchingTransactionsAsync(
            BudgetEntity budget,
            CancellationToken ct)
        {
            var transactions = new List<BudgetTransaction>();
            var rules = await GetEffectiveRulesAsync(budget, ct);

            if (ShouldIncludeProvider(rules, CapitecProvider))
            {
                var capitecTransactions = await _capitecBankService.GetTransactionsAsync(
                    new CapitecBankTransactionFilter
                    {
                        FromDate = budget.FromDate,
                        ToDate = budget.ToDate,
                        MinimumMoneyOut = 0.01m
                    },
                    ct);

                transactions.AddRange(capitecTransactions.Select(transaction => new BudgetTransaction(
                    CapitecProvider,
                    transaction.Date,
                    transaction.Description,
                    transaction.Classification,
                    Math.Abs(transaction.MoneyOut ?? 0m) + Math.Abs(transaction.Fee ?? 0m))));
            }

            if (ShouldIncludeProvider(rules, DiscoveryProvider))
            {
                var discoveryTransactions = await _discoveryBankService.GetTransactionsAsync(
                    new DiscoveryBankTransactionFilter
                    {
                        FromDate = budget.FromDate,
                        ToDate = budget.ToDate,
                        IsCredit = false
                    },
                    ct);

                transactions.AddRange(discoveryTransactions.Select(transaction => new BudgetTransaction(
                    DiscoveryProvider,
                    transaction.Date,
                    transaction.Details,
                    transaction.Type,
                    Math.Abs(transaction.Amount))));
            }

            return transactions
                .Where(transaction => MatchesAnyRule(rules, transaction))
                .Where(transaction => transaction.Amount > 0m)
                .OrderByDescending(transaction => transaction.Date)
                .ThenBy(transaction => transaction.Description)
                .ToList();
        }

        private async Task<IReadOnlyList<BudgetRuleEntity>> GetEffectiveRulesAsync(
            BudgetEntity budget,
            CancellationToken ct)
        {
            if (!budget.TransactionCategoryId.HasValue)
            {
                return budget.Rules
                    .OrderBy(rule => rule.Provider)
                    .ThenBy(rule => rule.Category)
                    .ThenBy(rule => rule.DescriptionContains)
                    .ToList();
            }

            var category = await _categorizationDb.TransactionCategories
                .AsNoTracking()
                .Include(item => item.Rules)
                .FirstOrDefaultAsync(
                    item => item.Id == budget.TransactionCategoryId.Value &&
                        item.UserId == budget.UserId,
                    ct);

            if (category == null)
            {
                return [];
            }

            return category.Rules
                .OrderBy(rule => rule.Provider)
                .ThenBy(rule => rule.Category)
                .ThenBy(rule => rule.DescriptionContains)
                .Select(rule => new BudgetRuleEntity
                {
                    Id = rule.Id,
                    UserId = rule.UserId,
                    Provider = rule.Provider,
                    Category = rule.Category,
                    DescriptionContains = rule.DescriptionContains
                })
                .ToList();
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

            return rules.Any(rule => MatchesRule(rule, transaction));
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

            if (!string.IsNullOrWhiteSpace(rule.DescriptionContains) &&
                !transaction.Description.Contains(rule.DescriptionContains, StringComparison.OrdinalIgnoreCase))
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
            IReadOnlyList<CreateBudgetRuleRequest> rules)
        {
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

            if (transactionCategoryId.HasValue && rules.Count > 0)
            {
                throw new InvalidOperationException("A budget can use a category or custom rules, not both.");
            }

            if (!transactionCategoryId.HasValue && rules.Count == 0)
            {
                throw new InvalidOperationException("Choose a category or add at least one budget rule.");
            }

            if (!transactionCategoryId.HasValue && rules.Any(rule =>
                    string.IsNullOrWhiteSpace(rule.Provider) &&
                    string.IsNullOrWhiteSpace(rule.Category) &&
                    string.IsNullOrWhiteSpace(rule.DescriptionContains)))
            {
                throw new InvalidOperationException("Each budget rule must match a provider, category, or description.");
            }
        }

        private async Task<IReadOnlyList<BudgetSalary>> ToSalaryDtosAsync(
            IReadOnlyCollection<BudgetSalaryEntity> salaries,
            CancellationToken ct)
        {
            var result = new List<BudgetSalary>();

            foreach (var salary in salaries)
            {
                for (var month = salary.FromMonth; month <= salary.ToMonth; month = month.AddMonths(1))
                {
                    var period = GetSalaryPeriod(month, salary.PayDay);
                    var allocated = await GetAllocatedSalaryAmountAsync(salary.Id, month, null, ct);
                    result.Add(new BudgetSalary(
                        salary.Id,
                        salary.Amount,
                        salary.PayDay,
                        salary.FromMonth,
                        salary.ToMonth,
                        month,
                        period.Start,
                        period.End,
                        allocated,
                        salary.Amount - allocated,
                        await GetBudgetCountForSalaryMonthAsync(salary.Id, month, ct)));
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
                    "This salary already funds one or more budgets and can no longer be changed.");
            }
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

            var period = GetSalaryPeriod(month, salary.PayDay);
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
            return await _budgetsDb.Budgets
                .AsNoTracking()
                .Where(budget => budget.UserId == _currentUser.UserId)
                .Where(budget => budget.SalaryId == salaryId)
                .Where(budget => budget.SalaryMonth == month)
                .Where(budget => !excludeBudgetId.HasValue || budget.Id != excludeBudgetId.Value)
                .SumAsync(budget => budget.Amount, ct);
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
                .CountAsync(ct);
        }

        private async Task<KMLabs.ZakaInsights.DataAccess.Categorization.Entities.TransactionCategory?> GetBudgetCategoryAsync(
            int? transactionCategoryId,
            CancellationToken ct)
        {
            if (!transactionCategoryId.HasValue)
            {
                return null;
            }

            var category = await _categorizationDb.TransactionCategories
                .AsNoTracking()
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

        private static BudgetRuleEntity ToRuleEntity(CreateBudgetRuleRequest request)
        {
            return new BudgetRuleEntity
            {
                Provider = Clean(request.Provider),
                Category = Clean(request.Category),
                DescriptionContains = Clean(request.DescriptionContains)
            };
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static DateTime? AsUtcDate(DateTime? value)
        {
            return value.HasValue
                ? DateTime.SpecifyKind(value.Value.Date, DateTimeKind.Utc)
                : null;
        }

        private static DateTime AsUtcMonth(DateTime value)
        {
            return DateTime.SpecifyKind(new DateTime(value.Year, value.Month, 1), DateTimeKind.Utc);
        }

        private static (DateTime Start, DateTime End) GetSalaryPeriod(DateTime salaryMonth, int payDay)
        {
            var end = DateTime.SpecifyKind(
                new DateTime(
                    salaryMonth.Year,
                    salaryMonth.Month,
                    GetClampedDay(salaryMonth.Year, salaryMonth.Month, payDay)),
                DateTimeKind.Utc);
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
    }
}
