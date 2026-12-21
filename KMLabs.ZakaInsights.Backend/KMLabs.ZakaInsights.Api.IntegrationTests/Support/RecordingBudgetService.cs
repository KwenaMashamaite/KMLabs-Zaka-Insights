using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Rules;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Support;

internal sealed class RecordingBudgetService : IBudgetService
{
    public Task<T> InWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return write(ct);
    }

    private readonly Dictionary<string, string> _failures = new(StringComparer.Ordinal);

    internal IReadOnlyList<Budget> Budgets { get; private set; } = [];
    internal IReadOnlyList<BudgetItem> BudgetItems { get; private set; } = [];
    internal IReadOnlyList<BudgetRuleOptions> RuleOptions { get; private set; } = [];
    internal IReadOnlyList<BudgetTransaction> Transactions { get; private set; } = [];
    internal DateTime? RequestedProposalMonth { get; private set; }
    internal DateTime? RequestedBudgetMonth { get; private set; }
    internal string? RequestedBudgetItemName { get; private set; }
    internal (DateTime FromMonth, DateTime ToMonth)? RequestedSpendSummaryRange { get; private set; }
    internal CreateBudgetRequest? CreateBudgetRequest { get; private set; }
    internal (int Id, UpdateBudgetRequest Request)? UpdateBudgetCall { get; private set; }
    internal int? DeletedBudgetId { get; private set; }
    internal int? FinalizedBudgetId { get; private set; }
    internal CreateBudgetItemRequest? CreateBudgetItemRequest { get; private set; }
    internal (int Id, UpdateBudgetItemRequest Request)? UpdateBudgetItemCall { get; private set; }
    internal int? DeletedBudgetItemId { get; private set; }
    internal int? TransactionBudgetItemId { get; private set; }
    internal bool? RequestedLedgerTransaction { get; private set; }

    internal void Reset()
    {
        _failures.Clear();
        RequestedProposalMonth = null;
        RequestedBudgetMonth = null;
        RequestedBudgetItemName = null;
        RequestedSpendSummaryRange = null;
        CreateBudgetRequest = null;
        UpdateBudgetCall = null;
        FinalizedBudgetId = null;
        DeletedBudgetId = null;
        CreateBudgetItemRequest = null;
        UpdateBudgetItemCall = null;
        DeletedBudgetItemId = null;
        TransactionBudgetItemId = null;
        RequestedLedgerTransaction = null;

        Budgets =
        [
            new Budget(
                41,
                32_500m,
                25,
                new DateTime(2026, 7, 1),
                new DateTime(2026, 7, 1),
                true,
                false,
                new DateTime(2026, 7, 1),
                new DateTime(2026, 6, 25),
                new DateTime(2026, 7, 24),
                19_250m,
                13_250m,
                3)
        ];
        BudgetItems =
        [
            CreateBudgetItem(
                71,
                "Groceries",
                4_500m,
                2_125.75m,
                "cart-shopping",
                [new BudgetRule(91, "capitec", "Groceries", "CHECKERS", DescriptionMatchType.Contains, "Retailers")],
                [new BudgetComponent(72, "Household", 800m, 320m, 2, false)])
        ];
        RuleOptions =
        [
            new BudgetRuleOptions(
                "capitec",
                ["Groceries", "Transport"],
                ["CHECKERS", "ENGEN"],
                [new TransactionDescriptionGroup("Groceries", ["CHECKERS"])])
        ];
        Transactions =
        [
            new BudgetTransaction(
                "capitec",
                new DateTime(2026, 7, 4),
                "CHECKERS HYPER",
                "Groceries",
                -845.60m,
                "1002345678"),
            new BudgetTransaction(
                "discovery",
                new DateTime(2026, 7, 12),
                "WOOLWORTHS FOOD",
                "Groceries",
                -1_280.15m,
                "9876543210")
        ];
    }

    internal void Fail(string operation, string message) => _failures[operation] = message;

    internal void ReplaceBudgetItems(IReadOnlyList<BudgetItem> items) => BudgetItems = items;

    public Task<IReadOnlyList<BudgetItem>> GetBudgetItemsAsync(CancellationToken ct = default)
    {
        ThrowIfFailed(nameof(GetBudgetItemsAsync));
        return Task.FromResult(BudgetItems);
    }

    public Task<IReadOnlyList<BudgetItem>> GetBudgetItemsAsync(
        DateTime? budgetMonth,
        string? name,
        CancellationToken ct = default)
    {
        ThrowIfFailed(nameof(GetBudgetItemsAsync));
        RequestedBudgetMonth = budgetMonth;
        RequestedBudgetItemName = name;
        return Task.FromResult(BudgetItems);
    }

    public Task<IReadOnlyList<Budget>> GetBudgetsAsync(CancellationToken ct = default)
    {
        ThrowIfFailed(nameof(GetBudgetsAsync));
        return Task.FromResult(Budgets);
    }

    public Task<IReadOnlyList<BudgetPeriodOption>> GetBudgetPeriodOptionsAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        IReadOnlyList<BudgetPeriodOption> options = Budgets.Select(budget => new BudgetPeriodOption(
            budget.Id, budget.Month, budget.PeriodStartDate, budget.PeriodEndDate, budget.IsFinalized,
            budget.FromMonth, budget.ToMonth)).ToList();
        return Task.FromResult(options);
    }

    public Task<Budget?> GetBudgetPeriodAsync(int id, DateTime budgetMonth, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(Budgets.SingleOrDefault(budget => budget.Id == id && budget.Month.Date == budgetMonth.Date));
    }

    public Task<IReadOnlyList<BudgetItem>> GetBudgetItemsForPeriodAsync(
        int budgetId, DateTime budgetMonth, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        IReadOnlyList<BudgetItem> items = BudgetItems.Where(item =>
            item.BudgetId == budgetId && item.BudgetMonth?.Date == budgetMonth.Date).ToList();
        return Task.FromResult(items);
    }

    public Task<BudgetItem?> GetBudgetItemAsync(int id, int budgetId, DateTime budgetMonth, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(BudgetItems.SingleOrDefault(item =>
            item.Id == id && item.BudgetId == budgetId && item.BudgetMonth?.Date == budgetMonth.Date));
    }

    public async Task<IReadOnlyList<BudgetItem>?> GetRecurringBudgetItemHistoryAsync(
        int id, int budgetId, DateTime budgetMonth, CancellationToken ct = default)
    {
        var item = await GetBudgetItemAsync(id, budgetId, budgetMonth, ct);
        if (item == null)
        {
            return null;
        }

        return BudgetItems.Where(candidate => item.IsRecurring && candidate.IsRecurring &&
            string.Equals(candidate.Name, item.Name, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    public Task<CurrentBudgetStatus> GetCurrentBudgetStatusAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var currentBudget = Budgets.FirstOrDefault();
        return Task.FromResult(new CurrentBudgetStatus(currentBudget, false));
    }

    public Task<IReadOnlyList<BudgetPeriodInfo>> GetBudgetPeriodsAsync(
        CancellationToken ct = default)
    {
        ThrowIfFailed(nameof(GetBudgetPeriodsAsync));
        IReadOnlyList<BudgetPeriodInfo> periods = Budgets
            .Select(budget => new BudgetPeriodInfo(
                budget.Id,
                budget.Month,
                budget.PeriodStartDate,
                budget.PeriodEndDate))
            .ToList();
        return Task.FromResult(periods);
    }

    public Task<IReadOnlyList<BudgetItemSpendSummary>> GetBudgetItemSpendSummariesAsync(
        DateTime fromBudgetMonth,
        DateTime toBudgetMonth,
        CancellationToken ct = default)
    {
        ThrowIfFailed(nameof(GetBudgetItemSpendSummariesAsync));
        RequestedSpendSummaryRange = (fromBudgetMonth, toBudgetMonth);
        IReadOnlyList<BudgetItemSpendSummary> summaries = BudgetItems
            .Where(item => !item.IsSystemGenerated && !item.IsComponent)
            .Where(item => item.BudgetId.HasValue && item.BudgetMonth.HasValue)
            .Where(item => item.BudgetMonth!.Value.Date >= fromBudgetMonth.Date)
            .Where(item => item.BudgetMonth!.Value.Date <= toBudgetMonth.Date)
            .Select(item => new BudgetItemSpendSummary(
                item.Id,
                item.BudgetId!.Value,
                item.BudgetMonth!.Value,
                item.Name,
                item.Amount,
                item.SpentAmount,
                item.IsMinimumAmount,
                item.TransactionCategoryName))
            .ToList();
        return Task.FromResult(summaries);
    }

    public Task<BudgetPeriodProposal> GetBudgetPeriodProposalAsync(
        DateTime budgetMonth,
        CancellationToken ct = default)
    {
        ThrowIfFailed(nameof(GetBudgetPeriodProposalAsync));
        RequestedProposalMonth = budgetMonth;
        return Task.FromResult(new BudgetPeriodProposal(budgetMonth, 28_750.50m));
    }

    public Task<IReadOnlyList<Budget>> CreateBudgetAsync(
        CreateBudgetRequest request,
        CancellationToken ct = default)
    {
        ThrowIfFailed(nameof(CreateBudgetAsync));
        CreateBudgetRequest = request;
        Budgets =
        [
            new Budget(
                42,
                request.Amount,
                request.PayDay,
                request.FromMonth,
                request.ToMonth,
                request.Confirmed,
                false,
                request.FromMonth,
                request.FromMonth.AddDays(request.PayDay - 1),
                request.ToMonth.AddMonths(1).AddDays(request.PayDay - 2),
                0m,
                request.Amount,
                0)
        ];
        return Task.FromResult(Budgets);
    }

    public Task<IReadOnlyList<Budget>> UpdateBudgetAsync(
        int id,
        UpdateBudgetRequest request,
        CancellationToken ct = default)
    {
        ThrowIfFailed(nameof(UpdateBudgetAsync));
        UpdateBudgetCall = (id, request);
        Budgets =
        [
            new Budget(
                id,
                request.Amount,
                request.PayDay,
                request.FromMonth,
                request.ToMonth,
                true,
                false,
                request.FromMonth,
                request.FromMonth.AddDays(request.PayDay - 1),
                request.ToMonth.AddMonths(1).AddDays(request.PayDay - 2),
                12_000m,
                request.Amount - 12_000m,
                2)
        ];
        return Task.FromResult(Budgets);
    }

    public Task DeleteBudgetAsync(int id, CancellationToken ct = default)
    {
        ThrowIfFailed(nameof(DeleteBudgetAsync));
        DeletedBudgetId = id;
        return Task.CompletedTask;
    }

    public Task<Budget> FinalizeBudgetAsync(int id, CancellationToken ct = default)
    {
        ThrowIfFailed(nameof(FinalizeBudgetAsync));
        FinalizedBudgetId = id;
        return Task.FromResult(Budgets[0] with { Id = id, IsFinalized = true });
    }

    public Task<IReadOnlyList<BudgetRuleOptions>> GetRuleOptionsAsync(CancellationToken ct = default)
    {
        ThrowIfFailed(nameof(GetRuleOptionsAsync));
        return Task.FromResult(RuleOptions);
    }

    public Task<BudgetItem> CreateBudgetItemAsync(
        CreateBudgetItemRequest request,
        CancellationToken ct = default)
    {
        ThrowIfFailed(nameof(CreateBudgetItemAsync));
        CreateBudgetItemRequest = request;
        return Task.FromResult(CreateBudgetItem(
            73,
            request.Name,
            request.Amount,
            675.25m,
            request.Icon ?? "wallet",
            request.Rules.Select((rule, index) => new BudgetRule(
                100 + index,
                rule.Provider,
                rule.Category,
                rule.DescriptionValue,
                rule.DescriptionMatchType,
                rule.Name)).ToList(),
            []));
    }

    public Task<BudgetItem> UpdateBudgetItemAsync(
        int id,
        UpdateBudgetItemRequest request,
        CancellationToken ct = default)
    {
        ThrowIfFailed(nameof(UpdateBudgetItemAsync));
        UpdateBudgetItemCall = (id, request);
        return Task.FromResult(CreateBudgetItem(
            id,
            request.Name,
            request.Amount,
            925.50m,
            request.Icon ?? "wallet",
            request.Rules.Select((rule, index) => new BudgetRule(
                200 + index,
                rule.Provider,
                rule.Category,
                rule.DescriptionValue,
                rule.DescriptionMatchType,
                rule.Name)).ToList(),
            []));
    }

    public Task DeleteBudgetItemAsync(int id, CancellationToken ct = default)
    {
        ThrowIfFailed(nameof(DeleteBudgetItemAsync));
        DeletedBudgetItemId = id;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<BudgetTransaction>> GetBudgetItemTransactionsAsync(
        int id,
        CancellationToken ct = default) =>
        GetBudgetItemTransactionsAsync(id, includeLedgerTransaction: false, ct: ct);

    public Task<IReadOnlyList<BudgetTransaction>> GetBudgetItemTransactionsAsync(
        int id,
        bool includeLedgerTransaction,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        ThrowIfFailed(nameof(GetBudgetItemTransactionsAsync));
        TransactionBudgetItemId = id;
        RequestedLedgerTransaction = includeLedgerTransaction;
        return Task.FromResult(Transactions);
    }

    public Task EnsureCategoryBudgetItemsRemainValidAsync(
        int categoryId,
        CancellationToken ct = default) => Task.CompletedTask;

    public Task DeleteUserDataAsync(string userId, CancellationToken ct = default) =>
        Task.CompletedTask;

    private void ThrowIfFailed(string operation)
    {
        if (_failures.TryGetValue(operation, out var message))
        {
            throw new InvalidOperationException(message);
        }
    }

    private static BudgetItem CreateBudgetItem(
        int id,
        string name,
        decimal amount,
        decimal spentAmount,
        string icon,
        IReadOnlyList<BudgetRule> rules,
        IReadOnlyList<BudgetComponent> components) =>
        new(
            id,
            name,
            icon,
            amount,
            false,
            true,
            false,
            false,
            null,
            null,
            null,
            null,
            41,
            new DateTime(2026, 7, 1),
            32_500m,
            19_250m,
            13_250m,
            new DateTime(2026, 6, 25),
            new DateTime(2026, 7, 24),
            spentAmount,
            amount - spentAmount,
            2,
            new DateTime(2026, 6, 20, 10, 30, 0, DateTimeKind.Utc),
            8,
            "Groceries",
            rules,
            components);
}
