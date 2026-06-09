using System.Transactions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Budgets.Context;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Banking.Discovery;
using KMLabs.ZakaInsights.DTOs.Budgets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using BudgetEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.Budget;
using BudgetRuleEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetRule;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class BudgetService : IBudgetService
    {
        private const string CapitecProvider = "Capitec";
        private const string DiscoveryProvider = "Discovery";

        private readonly BudgetsDbContext _budgetsDb;
        private readonly ICapitecBankService _capitecBankService;
        private readonly IDiscoveryBankService _discoveryBankService;
        private readonly ICurrentUserContext _currentUser;
        private readonly ILogger<BudgetService> _logger;

        public BudgetService(
            BudgetsDbContext budgetsDb,
            ICapitecBankService capitecBankService,
            IDiscoveryBankService discoveryBankService,
            ICurrentUserContext currentUser,
            ILogger<BudgetService> logger)
        {
            _budgetsDb = budgetsDb;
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
                .Include(budget => budget.Rules)
                .Where(budget => budget.UserId == _currentUser.UserId)
                .OrderBy(budget => budget.Name)
                .ToListAsync(ct);

            return await ToBudgetDtosAsync(budgets, ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BudgetRuleOptions>> GetRuleOptionsAsync(CancellationToken ct = default)
        {
            var capitecCategories = await _capitecBankService.GetTransactionCategoriesAsync(ct);
            var capitecDescriptions = await _capitecBankService.GetTransactionDescriptionsAsync(ct);
            var discoveryCategories = await _discoveryBankService.GetTransactionCategoriesAsync(ct);
            var discoveryDescriptions = await _discoveryBankService.GetTransactionDescriptionsAsync(ct);

            return
            [
                new BudgetRuleOptions(
                    CapitecProvider,
                    capitecCategories,
                    capitecDescriptions),
                new BudgetRuleOptions(
                    DiscoveryProvider,
                    discoveryCategories,
                    discoveryDescriptions)
            ];
        }

        /// <inheritdoc />
        public async Task<Budget> CreateBudgetAsync(CreateBudgetRequest request, CancellationToken ct = default)
        {
            ValidateBudget(request.Name, request.Amount, request.FromDate, request.ToDate, request.Rules);

            var budget = new BudgetEntity
            {
                UserId = _currentUser.UserId,
                Name = request.Name.Trim(),
                Amount = request.Amount,
                FromDate = AsUtcDate(request.FromDate),
                ToDate = AsUtcDate(request.ToDate),
                CreatedAtUtc = DateTime.UtcNow
            };

            foreach (var rule in request.Rules.Select(ToRuleEntity))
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
            ValidateBudget(request.Name, request.Amount, request.FromDate, request.ToDate, request.Rules);

            var budget = await _budgetsDb.Budgets
                .Include(budget => budget.Rules)
                .FirstOrDefaultAsync(budget => budget.Id == id && budget.UserId == _currentUser.UserId, ct);

            if (budget == null)
            {
                throw new InvalidOperationException("Budget not found.");
            }

            budget.Name = request.Name.Trim();
            budget.Amount = request.Amount;
            budget.FromDate = AsUtcDate(request.FromDate);
            budget.ToDate = AsUtcDate(request.ToDate);

            _budgetsDb.BudgetRules.RemoveRange(budget.Rules);
            budget.Rules.Clear();

            foreach (var rule in request.Rules.Select(ToRuleEntity))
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
        }

        private async Task<IReadOnlyList<Budget>> ToBudgetDtosAsync(
            IReadOnlyCollection<BudgetEntity> budgets,
            CancellationToken ct)
        {
            var result = new List<Budget>();

            foreach (var budget in budgets)
            {
                var transactions = await GetMatchingTransactionsAsync(budget, ct);
                var spent = transactions.Sum(transaction => transaction.Amount);

                result.Add(new Budget(
                    budget.Id,
                    budget.Name,
                    budget.Amount,
                    budget.FromDate,
                    budget.ToDate,
                    spent,
                    budget.Amount - spent,
                    transactions.Count,
                    budget.CreatedAtUtc,
                    budget.Rules
                        .OrderBy(rule => rule.Provider)
                        .ThenBy(rule => rule.Category)
                        .ThenBy(rule => rule.DescriptionContains)
                        .Select(rule => new BudgetRule(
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

            if (ShouldIncludeProvider(budget, CapitecProvider))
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

            if (ShouldIncludeProvider(budget, DiscoveryProvider))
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
                .Where(transaction => MatchesAnyRule(budget, transaction))
                .Where(transaction => transaction.Amount > 0m)
                .OrderByDescending(transaction => transaction.Date)
                .ThenBy(transaction => transaction.Description)
                .ToList();
        }

        private static bool ShouldIncludeProvider(BudgetEntity budget, string provider)
        {
            return budget.Rules.Count == 0 ||
                budget.Rules.Any(rule =>
                    string.IsNullOrWhiteSpace(rule.Provider) ||
                    string.Equals(rule.Provider, provider, StringComparison.OrdinalIgnoreCase));
        }

        private static bool MatchesAnyRule(BudgetEntity budget, BudgetTransaction transaction)
        {
            if (budget.Rules.Count == 0)
            {
                return true;
            }

            return budget.Rules.Any(rule => MatchesRule(rule, transaction));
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
            DateTime? fromDate,
            DateTime? toDate,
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

            if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
            {
                throw new InvalidOperationException("Budget start date cannot be after the end date.");
            }

            if (rules.Count == 0)
            {
                throw new InvalidOperationException("Add at least one budget rule.");
            }

            if (rules.Any(rule =>
                    string.IsNullOrWhiteSpace(rule.Provider) &&
                    string.IsNullOrWhiteSpace(rule.Category) &&
                    string.IsNullOrWhiteSpace(rule.DescriptionContains)))
            {
                throw new InvalidOperationException("Each budget rule must match a provider, category, or description.");
            }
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
    }
}
