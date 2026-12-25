using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Insights;
using KMLabs.ZakaInsights.DTOs.Loans;
using KMLabs.ZakaInsights.DTOs.Loans.CreditCards;
using KMLabs.ZakaInsights.DTOs.Savings;

namespace KMLabs.ZakaInsights.Application.Services;

/// <summary>Composes owner-scoped banking, budget, savings and debt services for financial analysis.</summary>
public sealed class FinancialInsightsService : IFinancialInsightsService
{
    private readonly IFinancialDataService _financial;
    private readonly IBudgetService _budgets;
    private readonly ISavingsService _savings;
    private readonly ILoanService _loans;
    private readonly TimeProvider _time;

    /// <summary>Creates the insights service with the canonical financial services.</summary>
    public FinancialInsightsService(IFinancialDataService financial, IBudgetService budgets, ISavingsService savings,
        ILoanService loans, TimeProvider time)
    {
        _financial = financial;
        _budgets = budgets;
        _savings = savings;
        _loans = loans;
        _time = time;
    }

    /// <inheritdoc />
    public async Task<InsightSnapshot> GetAsync(InsightRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var today = _time.GetUtcNow().ToOffset(TimeSpan.FromHours(2)).Date;
        var (from, to) = ValidateDates(request, today);
        var allAccounts = await _financial.GetAccountsAsync(ct);
        var selected = SelectAccounts(allAccounts, request);
        if (request.UseLatestCoveredDay && from.Year == today.Year && from.Month == today.Month && selected.Length > 0 &&
            selected.All(account => account.StatementToDate.HasValue))
        {
            var coveredEnd = selected.Min(account => account.StatementToDate!.Value.Date);
            if (coveredEnd >= from && coveredEnd < to)
            {
                to = coveredEnd;
            }
        }

        var all = selected.Length == allAccounts.Count;
        var (previousFrom, previousTo) = FinancialInsightEngine.PreviousPeriod(from, to);

        var current = await ReadTransactions(selected, allAccounts, request.Filter, from, to, ct);
        var previous = await ReadTransactions(selected, allAccounts, request.Filter, previousFrom, previousTo, ct);
        var period = new InsightPeriod(from, to, FinancialInsightEngine.HasCoverage(selected, from, to), current.Transactions.Count > 0);
        var comparison = new InsightPeriod(previousFrom, previousTo,
            FinancialInsightEngine.HasCoverage(selected, previousFrom, previousTo), previous.Transactions.Count > 0);
        var fullMonths = from.Day == 1 && to.Day == DateTime.DaysInMonth(to.Year, to.Month) && from.Month == to.Month && from.Year == to.Year;
        var comparable = period.Complete && comparison.Complete &&
            (fullMonths || (to - from).Days == (previousTo - previousFrom).Days);
        var analysis = FinancialInsightEngine.Analyse(current, previous, period, comparison, comparable);
        var findings = analysis.Findings.ToList();

        // These services share scoped EF contexts; sequence calls rather than issuing concurrent
        // queries against one context. Balances and goals represent their latest reported state.
        var debt = await _loans.GetOverviewAsync(ct);
        var credit = await _loans.GetCreditCardOverviewAsync(ct);
        var position = Position(allAccounts, debt, credit);
        var currentPeriod = new InsightPeriod(today, today, position.Complete, allAccounts.Count > 0);
        var goals = await _savings.GetGoalsAsync(ct);
        var priorGoals = goals.Count > 0 ? await _savings.GetGoalsAsOfAsync(today.AddDays(-30), ct) : [];
        AddSavings(goals, priorGoals, currentPeriod, findings);
        AddCredit(position, credit, currentPeriod, findings);
        AddRepayments(analysis.Current, analysis.Categories, period, findings);
        await AddBudgets(to, today, allAccounts, findings, ct);
        if (all && comparable && IsUnfiltered(request.Filter))
        {
            AddHistoricalBalances(selected, current.Transactions, previous.Transactions, period, comparison, findings);
        }

        return new InsightSnapshot(period, comparison, analysis.Current, analysis.Previous, analysis.Categories,
            FinancialInsightEngine.Rank(findings), position, selected.Length, all, allAccounts.SelectMany(account => account.StatementMonths)
                .Select(month => month.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture))
                .Distinct().OrderByDescending(month => month).ToArray());
    }

    /// <inheritdoc />
    public async Task<InsightTransactionPage> GetTransactionsAsync(InsightTransactionRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Scope);
        if (request.Offset < 0 || request.Flow is not (null or "moneyIn" or "moneyOut" or "fees"))
        {
            throw new ArgumentException("Invalid transaction page or flow.");
        }

        var (from, to) = ValidateDates(request.Scope, _time.GetUtcNow().ToOffset(TimeSpan.FromHours(2)).Date);
        var allAccounts = await _financial.GetAccountsAsync(ct);
        var accounts = SelectAccounts(allAccounts, request.Scope);
        var result = await ReadTransactions(accounts, allAccounts, request.Scope.Filter, from, to, ct);
        var records = request.Flow == null
            ? result.Transactions.Where(row => row.IsReportable && !row.IsMatchedInternalTransfer)
            : FinancialInsightEngine.FlowTransactions(result.Transactions, request.Flow);
        var matching = records.Where(row => request.Category == null || row.Category == request.Category)
            .Where(row => request.Merchant == null || FinancialInsightEngine.Name(row) == request.Merchant)
            .OrderByDescending(row => row.Date).ThenBy(row => row.Provider).ThenByDescending(row => row.Id).ToArray();
        return new InsightTransactionPage(matching.Skip(request.Offset).Take(50).ToArray(), matching.Length, request.Offset);
    }

    private static (DateTime From, DateTime To) ValidateDates(InsightRequest request, DateTime today)
    {
        var from = request.FromDate.Date;
        var to = request.ToDate.Date < today ? request.ToDate.Date : today;
        if (from.Year < 1900 || from > to || (to - from).Days > 366 || request.ToDate.Date < request.FromDate.Date)
        {
            throw new ArgumentException("Choose a valid activity period of up to one year ending on or before today.");
        }

        return (from, to);
    }

    private static ZInAccount[] SelectAccounts(IReadOnlyList<ZInAccount> allAccounts, InsightRequest request)
    {
        return allAccounts.Where(account =>
            (request.Providers == null || request.Providers.Count == 0 || request.Providers.Contains(account.Provider, StringComparer.OrdinalIgnoreCase)) &&
            (request.Accounts == null || request.Accounts.Count == 0 || request.Accounts.Any(reference =>
                string.Equals(reference.Provider, account.Provider, StringComparison.OrdinalIgnoreCase) && reference.AccountNumber == account.AccountNumber)) &&
            (request.Filter?.AccountNumbers == null || request.Filter.AccountNumbers.Count == 0 ||
                request.Filter.AccountNumbers.Contains(account.AccountNumber))).ToArray();
    }

    private async Task<ZInTransactionQueryResult> ReadTransactions(IReadOnlyList<ZInAccount> accounts,
        IReadOnlyList<ZInAccount> allAccounts, ZInTransactionFilter? filter, DateTime from, DateTime to, CancellationToken ct)
    {
        if (accounts.Count == 0)
        {
            return new ZInTransactionQueryResult([], []);
        }

        ZInMultiProviderTransactionQueryRequest Query(IReadOnlyList<ZInAccount> scope, ZInTransactionFilter? criteria)
        {
            var queries = scope.GroupBy(account => account.Provider)
                .Select(group => new ZInProviderTransactionQuery(group.Key, (criteria ?? new ZInTransactionFilter()) with
                {
                    AccountNumbers = group.Select(account => account.AccountNumber).Distinct().ToArray(),
                    FromDate = from,
                    ToDate = to.AddDays(1).AddTicks(-1)
                })).ToArray();
            return new ZInMultiProviderTransactionQueryRequest(queries);
        }

        var result = await _financial.QueryTransactionsAsync(Query(accounts, filter), ct);
        if (accounts.Count == allAccounts.Count && IsUnfiltered(filter))
        {
            return result;
        }

        // Match transfers with the whole owned account scope before filtering them out of
        // reporting; selecting one side of a transfer must not turn it into income or spend.
        var complete = await _financial.QueryTransactionsAsync(Query(allAccounts, null), ct);
        var matches = complete.Transactions.Where(row => row.IsMatchedInternalTransfer)
            .ToLookup(row => (row.Provider, row.AccountNumber, row.Id));
        var scoped = result.Transactions.Select(row =>
        {
            var matched = matches[(row.Provider, row.AccountNumber, row.Id)].FirstOrDefault();
            return row with
            {
                IsMatchedInternalTransfer = matched != null,
                IsMatchedCrossBankTransfer = matched?.IsMatchedCrossBankTransfer ?? false,
                TransferMatchId = matched?.TransferMatchId
            };
        }).ToArray();
        return FinancialTransactionQueryProcessor.Process(scoped, new ZInTransactionFilter());
    }

    private static bool IsUnfiltered(ZInTransactionFilter? filter)
    {
        return filter == null || string.IsNullOrWhiteSpace(filter.AccountType) && string.IsNullOrWhiteSpace(filter.Category)
            && string.IsNullOrWhiteSpace(filter.Description) && string.IsNullOrWhiteSpace(filter.CardReference) &&
            filter.Flow == null && filter.MinimumAmount == null && filter.MaximumAmount == null &&
            filter.MinimumMoneyIn == null && filter.MaximumMoneyIn == null && filter.MinimumMoneyOut == null &&
            filter.MaximumMoneyOut == null && filter.MinimumFee == null && filter.MaximumFee == null &&
            filter.MinimumBalance == null && filter.MaximumBalance == null;
    }

    private static InsightPosition Position(IReadOnlyList<ZInAccount> accounts, ZInLoanOverview debt, ZInCreditCardOverview credit)
    {
        decimal? Balance(ZInAccountKind kind)
        {
            var matches = accounts.Where(account => account.Kind == kind).ToArray();
            if (accounts.Count == 0 || matches.Any(account => !(account.CurrentBalance ?? account.AvailableBalance).HasValue))
            {
                return null;
            }

            return matches.Sum(account => account.CurrentBalance ?? account.AvailableBalance ?? 0);
        }

        var cash = Balance(ZInAccountKind.Transactional);
        var savings = Balance(ZInAccountKind.Savings);
        var creditAccounts = accounts.Where(account => account.Kind == ZInAccountKind.Credit).ToArray();
        var hasDebt = creditAccounts.Length == credit.CreditCards.Count;
        decimal? reportedDebt = hasDebt && accounts.Count > 0 ? debt.TotalDebt : null;
        var dates = accounts.Select(account => account.StatementToDate)
            .Concat(credit.CreditCards.Select(card => (DateTime?)card.DataThrough)).ToArray();
        var date = dates.Length > 0 && dates.All(date => date.HasValue) ? dates.Min() : null;
        var complete = cash.HasValue && savings.HasValue && reportedDebt.HasValue && date.HasValue;
        return new InsightPosition(date, cash, savings, reportedDebt, complete ? cash + savings - reportedDebt : null,
            hasDebt && credit.CreditCards.Count > 0 ? credit.CombinedCreditLimit : null,
            hasDebt && credit.CreditCards.Count > 0 ? credit.AvailableCredit : null,
            hasDebt && credit.CombinedCreditLimit > 0 ? credit.OverallUtilizationPercent : null, debt.Categories, complete);
    }

    private static void AddSavings(IEnumerable<SavingsGoal> goals, IReadOnlyList<SavingsGoal> previousGoals, InsightPeriod period, List<InsightFinding> findings)
    {
        foreach (var goal in goals.Where(goal => goal.TargetAmount > 0 &&
            (goal.Status.Equals("In progress", StringComparison.OrdinalIgnoreCase) || goal.CompletedAtUtc?.Date >= period.To.AddDays(-30) ||
                goal.TargetDate.Date >= period.To.AddDays(-30))))
        {
            var remaining = Math.Max(goal.TargetAmount - goal.SavedAmount, 0);
            var ratio = goal.SavedAmount / goal.TargetAmount;
            if (remaining == 0 && (goal.CompletedAtUtc == null || goal.CompletedAtUtc.Value.Date >= period.To.AddDays(-30)))
            {
                findings.Add(FinancialInsightEngine.Finding("savings-completed", "Savings", $"{goal.Name} reached its target",
                    $"You saved {FinancialInsightEngine.Money(goal.SavedAmount)} towards a {FinancialInsightEngine.Money(goal.TargetAmount)} target.",
                    goal.TargetAmount, goal.SavedAmount, goal.TargetAmount, "positive", 2, period, "savings", itemId: goal.Id));
            }
            else if (remaining > 0 && ratio >= 0.8m)
            {
                findings.Add(FinancialInsightEngine.Finding("savings-near", "Savings", $"{FinancialInsightEngine.Money(remaining)} to reach {goal.Name}",
                    $"You have saved {FinancialInsightEngine.Money(goal.SavedAmount)} of your {FinancialInsightEngine.Money(goal.TargetAmount)} goal.",
                    remaining, goal.SavedAmount, goal.TargetAmount, "positive", 2, period, "savings", itemId: goal.Id));
            }
            else if (remaining > 0 && previousGoals.FirstOrDefault(previous => previous.Id == goal.Id && previous.TargetAmount == goal.TargetAmount) is { } previous &&
                new[] { 0.75m, 0.5m, 0.25m }.FirstOrDefault(milestone => ratio >= milestone && previous.SavedAmount / goal.TargetAmount < milestone) is var milestone && milestone > 0)
            {
                findings.Add(FinancialInsightEngine.Finding("savings-milestone", "Savings", $"{goal.Name} reached {milestone:P0} of its target",
                    $"Allocated savings increased from {FinancialInsightEngine.Money(previous.SavedAmount)} to {FinancialInsightEngine.Money(goal.SavedAmount)} in the last 30 days.",
                    Math.Max(goal.SavedAmount - previous.SavedAmount, 0), goal.SavedAmount, previous.SavedAmount, "positive", 2, period, "savings", itemId: goal.Id));
            }
            else if (remaining > 0 && goal.TargetDate.Date > goal.StartDate.Date && period.To > goal.StartDate.Date)
            {
                var elapsed = Math.Min(1m, (decimal)(period.To - goal.StartDate.Date).Days / (goal.TargetDate.Date - goal.StartDate.Date).Days);
                var expected = goal.TargetAmount * elapsed;
                if (elapsed >= 0.25m && expected - goal.SavedAmount >= Math.Max(100m, goal.TargetAmount * 0.15m))
                {
                    findings.Add(FinancialInsightEngine.Finding("savings-pace", "Savings", $"{goal.Name} is behind an even savings pace",
                        $"At an even pace towards your target date, you would have saved {FinancialInsightEngine.Money(expected)} by now. {FinancialInsightEngine.Money(remaining)} remains.",
                        expected - goal.SavedAmount, goal.SavedAmount, expected, "risk", 2, period, "savings", itemId: goal.Id));
                }
            }
        }
    }

    private static void AddCredit(InsightPosition position, ZInCreditCardOverview credit,
        InsightPeriod period, List<InsightFinding> findings)
    {
        if (position.Utilization >= 0 && credit.CombinedCreditLimit > 0 && position.Utilization >= 70)
        {
            findings.Add(FinancialInsightEngine.Finding("credit-utilisation", "Debt and credit", $"{position.Utilization:N0}% of recorded credit is in use",
                $"Your recorded credit-card balance is {FinancialInsightEngine.Money(credit.TotalOwed)}, with {FinancialInsightEngine.Money(credit.AvailableCredit)} available.",
                credit.TotalOwed, credit.TotalOwed, credit.CombinedCreditLimit, "risk", 3, period, "loans"));
        }

        if (position.Net < 0 && position.Debt.HasValue)
        {
            var top = position.DebtCategories.OrderByDescending(category => category.AmountOwed).FirstOrDefault();
            var explanation = "This is the latest imported cash and savings less recorded debts; it excludes other assets and any debts not recorded in the app.";
            if (top != null)
            {
                explanation += $" {top.DisplayName} accounts for {top.Percentage:N0}% of recorded debt.";
            }

            findings.Add(FinancialInsightEngine.Finding("net-position", "Financial position", "Recorded debt exceeds cash and savings",
                explanation, -position.Net.Value, position.Cash + position.Savings, position.Debt, "risk", 1, period, "position"));
        }
    }

    private static void AddRepayments(InsightMovement? movement, IReadOnlyList<InsightCategory> categories,
        InsightPeriod period, List<InsightFinding> findings)
    {
        if (!period.Complete || movement == null || movement.Income <= 0)
        {
            return;
        }

        var repayments = categories.Where(row => row.Flow == "moneyOut" &&
            (row.Name.Equals("Loan payments", StringComparison.OrdinalIgnoreCase) ||
             row.Name.Equals("Loan repayments", StringComparison.OrdinalIgnoreCase) ||
             row.Name.Equals("Debt repayments", StringComparison.OrdinalIgnoreCase))).Sum(row => row.Current);
        if (repayments > 0 && repayments / movement.Income >= 0.15m)
        {
            findings.Add(FinancialInsightEngine.Finding("repayment-income", "Debt and credit",
                $"{repayments / movement.Income:P0} of recorded income went to categorised loan repayments",
                $"Transactions categorised as loan or debt repayments totalled {FinancialInsightEngine.Money(repayments)} against recorded income of {FinancialInsightEngine.Money(movement.Income)}. Other repayments may not be identified in those categories.",
                repayments, repayments, movement.Income, "neutral", 1, period, "loans"));
        }
    }

    private async Task AddBudgets(DateTime selectedEnd, DateTime today, IReadOnlyList<ZInAccount> accounts,
        List<InsightFinding> findings, CancellationToken ct)
    {
        var periods = await _budgets.GetBudgetPeriodOptionsAsync(ct);
        var selected = periods.FirstOrDefault(option => option.PeriodStartDate.Date <= selectedEnd && option.PeriodEndDate.Date >= selectedEnd);
        if (selected == null)
        {
            return;
        }

        var budget = await _budgets.GetBudgetPeriodAsync(selected.Id, selected.Month, ct);
        if (budget == null)
        {
            return;
        }

        var items = await _budgets.GetBudgetItemsForPeriodAsync(selected.Id, selected.Month, ct);
        var end = budget.PeriodEndDate.Date < today ? budget.PeriodEndDate.Date : today;
        var period = new InsightPeriod(budget.PeriodStartDate.Date, end,
            FinancialInsightEngine.HasCoverage(accounts, budget.PeriodStartDate.Date, end), items.Any(item => item.TransactionCount > 0));
        var includedChildren = items.SelectMany(item => item.Components.Where(component => !component.IsExcluded))
            .Select(component => component.BudgetItemId).ToHashSet();
        var regular = items.Where(item => !item.IsSystemGenerated && !includedChildren.Contains(item.Id)).ToArray();
        var unallocated = items.FirstOrDefault(item => item.IsSystemGenerated && item.Name == "Unallocated transactions");
        var daysRemaining = Math.Max(0, (budget.PeriodEndDate.Date - end).Days);
        var total = regular.Sum(item => item.SpentAmount) + (unallocated?.SpentAmount ?? 0);
        var planned = regular.Sum(item => item.Amount);
        var difference = total - planned;
        if ((planned > 0 || total > 0) && (difference > 0 || (period.Complete && daysRemaining == 0 && difference < -100)))
        {
            var leading = regular.Where(item => item.SpentAmount > item.Amount).OrderByDescending(item => item.SpentAmount - item.Amount).FirstOrDefault();
            var explanation = $"Recorded spending in this budget period is {FinancialInsightEngine.Money(total)} against {FinancialInsightEngine.Money(planned)} allocated to budget items.";
            if (leading != null)
            {
                explanation += $" {leading.Name} is {FinancialInsightEngine.Money(leading.SpentAmount - leading.Amount)} over its target.";
            }

            if (total > budget.Amount)
            {
                explanation += $" Recorded spending also exceeds the full period budget by {FinancialInsightEngine.Money(total - budget.Amount)}.";
            }

            findings.Add(FinancialInsightEngine.Finding("budget-overall", "Budget", $"{FinancialInsightEngine.Money(difference)} {(difference > 0 ? "over" : "under")} budget",
                explanation, Math.Abs(difference), total, planned, difference > 0 ? "risk" : "positive", 3, period, "budget",
                budgetId: budget.Id, budgetMonth: budget.Month));
        }

        foreach (var item in regular.Where(item => item.Amount > 0))
        {
            var excess = item.SpentAmount - item.Amount;
            if (excess > 0 && !item.IsMinimumAmount)
            {
                findings.Add(FinancialInsightEngine.Finding("budget-item-over", "Budget", $"{item.Name} is {FinancialInsightEngine.Money(excess)} over budget",
                    $"Recorded spending is {FinancialInsightEngine.Money(item.SpentAmount)} against a {FinancialInsightEngine.Money(item.Amount)} limit.",
                    excess, item.SpentAmount, item.Amount, "risk", 3, period, "budget", item.Name, item.Id, budget.Id, budget.Month));
            }
            else if (item.IsMinimumAmount && excess < 0 && daysRemaining == 0 && period.Complete)
            {
                findings.Add(FinancialInsightEngine.Finding("budget-minimum", "Budget", $"{item.Name} is below its minimum target",
                    $"{FinancialInsightEngine.Money(-excess)} remained at the end of the budget period.", -excess,
                    item.SpentAmount, item.Amount, "risk", 2, period, "budget", item.Name, item.Id, budget.Id, budget.Month));
            }
            else if (!item.IsMinimumAmount && daysRemaining > 0 && period.Complete && item.TransactionCount >= 3)
            {
                var elapsed = (end - budget.PeriodStartDate.Date).Days + 1;
                var duration = (budget.PeriodEndDate.Date - budget.PeriodStartDate.Date).Days + 1;
                var projected = elapsed > 0 ? item.SpentAmount / elapsed * duration : 0;
                if (elapsed >= 7 && item.SpentAmount >= item.Amount * 0.7m && projected > item.Amount * 1.15m)
                {
                    findings.Add(FinancialInsightEngine.Finding("budget-pace", "Budget", $"{item.Name} may exceed its budget",
                        $"Based on {elapsed} days of recorded spending, an unchanged pace would reach {FinancialInsightEngine.Money(projected)}. This is an estimate, not actual spending.",
                        projected - item.Amount, projected, item.Amount, "risk", 2, period, "budget", item.Name, item.Id, budget.Id, budget.Month, projection: true));
                }
            }
        }

        if (unallocated != null && unallocated.TransactionCount > 0)
        {
            findings.Add(FinancialInsightEngine.Finding("unallocated", "Budget", $"{unallocated.TransactionCount} unallocated transactions",
                $"{FinancialInsightEngine.Money(unallocated.SpentAmount)} of recorded spending has not been allocated to a budget item.",
                Math.Abs(unallocated.SpentAmount), unallocated.SpentAmount, null, "neutral", 2, period, "budget",
                unallocated.Name, unallocated.Id, budget.Id, budget.Month));
        }

        var history = periods.Where(option => option.Month < budget.Month && option.IsFinalized).OrderByDescending(option => option.Month).Take(2).ToArray();
        if (history.Length == 2 && regular.Any(item => !item.IsMinimumAmount && item.SpentAmount > item.Amount))
        {
            var previous = await _budgets.GetBudgetItemSpendSummariesAsync(history.Min(option => option.Month), history.Max(option => option.Month), ct);
            foreach (var item in regular.Where(item => !item.IsMinimumAmount && item.SpentAmount > item.Amount))
            {
                var matches = previous.Where(row => !row.IsMinimumAmount && row.Name == item.Name && row.Spent > row.Target)
                    .Select(row => row.BudgetMonth).Distinct().Count();
                if (matches >= 2)
                {
                    findings.Add(FinancialInsightEngine.Finding("budget-repeat", "Budget", $"{item.Name} has exceeded its target repeatedly",
                        "The same named budget item exceeded its target in the current and two previous finalized periods.",
                        item.SpentAmount - item.Amount, item.SpentAmount, item.Amount, "risk", 3, period, "budget",
                        item.Name, item.Id, budget.Id, budget.Month));
                }
            }
        }
    }

    private static void AddHistoricalBalances(IReadOnlyList<ZInAccount> accounts, IReadOnlyList<ZInTransaction> current,
        IReadOnlyList<ZInTransaction> previous, InsightPeriod period, InsightPeriod comparison, List<InsightFinding> findings)
    {
        decimal? Balance(ZInAccount account, IReadOnlyList<ZInTransaction> records, DateTime end)
        {
            var closing = account.StatementCoverage.Where(range => range.To.Date == end.Date && range.ClosingBalance.HasValue)
                .Select(range => range.ClosingBalance!.Value).Distinct().ToArray();
            if (closing.Length == 1)
            {
                return closing[0];
            }

            var rows = records.Where(row => row.Provider == account.Provider && row.AccountNumber == account.AccountNumber &&
                row.ParentTransactionId == null && row.Balance.HasValue).OrderByDescending(row => row.Date).ToArray();
            if (rows.Length == 0)
            {
                return null;
            }

            var last = rows.Where(row => row.Date == rows[0].Date).Select(row => row.Balance!.Value).Distinct().ToArray();
            return last.Length == 1 ? last[0] : null;
        }

        var netNow = 0m;
        var netBefore = 0m;
        var complete = true;
        foreach (var kind in new[] { ZInAccountKind.Transactional, ZInAccountKind.Savings, ZInAccountKind.Credit })
        {
            var subset = accounts.Where(account => account.Kind == kind).ToArray();
            var now = subset.Select(account => Balance(account, current, period.To)).ToArray();
            var before = subset.Select(account => Balance(account, previous, comparison.To)).ToArray();
            if (subset.Length == 0)
            {
                continue;
            }

            if (now.Any(value => !value.HasValue) || before.Any(value => !value.HasValue))
            {
                complete = false;
                continue;
            }

            // Credit balances have provider-specific signs; use the same conventions as the loan projection.
            decimal Value(decimal amount, ZInAccount account) => kind != ZInAccountKind.Credit ? amount :
                account.Provider.Equals("capitec", StringComparison.OrdinalIgnoreCase) ? Math.Abs(amount) : Math.Max(-amount, 0);
            var newTotal = now.Select((value, index) => Value(value!.Value, subset[index])).Sum();
            var oldTotal = before.Select((value, index) => Value(value!.Value, subset[index])).Sum();
            netNow += kind == ZInAccountKind.Credit ? -newTotal : newTotal;
            netBefore += kind == ZInAccountKind.Credit ? -oldTotal : oldTotal;
            var change = newTotal - oldTotal;
            if (Math.Abs(change) < Math.Max(100m, Math.Abs(oldTotal) * 0.1m))
            {
                continue;
            }

            var label = kind == ZInAccountKind.Credit ? "Recorded credit debt" : kind == ZInAccountKind.Savings ? "Savings balances" : "Cash balances";
            var positive = kind == ZInAccountKind.Credit ? change < 0 : change > 0;
            findings.Add(FinancialInsightEngine.Finding("balance-change-" + kind, label,
                $"{label} {(change > 0 ? "increased" : "decreased")} by {FinancialInsightEngine.Money(change)}",
                $"The latest unambiguous recorded balances in each comparison period changed from {FinancialInsightEngine.Money(oldTotal)} to {FinancialInsightEngine.Money(newTotal)}.",
                Math.Abs(change), newTotal, oldTotal, positive ? "positive" : "risk", 1, period, "position"));
        }
        decimal? AvailableCredit(DateTime end)
        {
            var creditAccounts = accounts.Where(account => account.Kind == ZInAccountKind.Credit).ToArray();
            var available = creditAccounts.Select(account => account.StatementCoverage
                .Where(range => range.To.Date == end.Date && range.AvailableCredit.HasValue)
                .Select(range => range.AvailableCredit!.Value).Distinct().ToArray()).ToArray();
            return available.Length > 0 && available.All(values => values.Length == 1) ? available.Sum(values => values[0]) : null;
        }

        var oldCredit = AvailableCredit(comparison.To);
        var newCredit = AvailableCredit(period.To);
        if (oldCredit.HasValue && newCredit.HasValue && Math.Abs(newCredit.Value - oldCredit.Value) >= 100)
        {
            findings.Add(FinancialInsightEngine.Finding("available-credit-change", "Debt and credit",
                $"Available credit {(newCredit > oldCredit ? "increased" : "decreased")} by {FinancialInsightEngine.Money(newCredit.Value - oldCredit.Value)}",
                $"Statement-end available credit changed from {FinancialInsightEngine.Money(oldCredit.Value)} to {FinancialInsightEngine.Money(newCredit.Value)}. An increase in available credit is not savings.",
                Math.Abs(newCredit.Value - oldCredit.Value), newCredit, oldCredit, "neutral", 1, period, "loans"));
        }

        if (complete && accounts.Count > 0 && Math.Abs(netNow - netBefore) >= 100)
        {
            findings.Add(FinancialInsightEngine.Finding("net-position-change", "Financial position",
                $"Recorded net position {(netNow > netBefore ? "improved" : "declined")} by {FinancialInsightEngine.Money(netNow - netBefore)}",
                "The latest unambiguous recorded cash and savings less credit balances in each complete period were compared. Unrecorded assets and debts are excluded.",
                Math.Abs(netNow - netBefore), netNow, netBefore, netNow > netBefore ? "positive" : "risk", 2, period, "position"));
        }
    }
}
