using System.Globalization;
using KMLabs.ZakaInsights.Application.Models.Insights;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Insights;
using KMLabs.ZakaInsights.DTOs.Savings;

namespace KMLabs.ZakaInsights.Application.Services;

/// <summary>Pure rules for comparing recorded financial activity and ranking meaningful findings.</summary>
internal static class FinancialInsightEngine
{
    internal static (DateTime From, DateTime To) PreviousPeriod(DateTime from, DateTime to)
    {
        var days = (to - from).Days + 1;
        if (from.Day == 1 && from.Year == to.Year && from.Month == to.Month)
        {
            var previous = from.AddMonths(-1);
            var previousEnd = from.AddDays(-1);
            return (previous, to.Day == DateTime.DaysInMonth(to.Year, to.Month)
                ? previousEnd : previous.AddDays(Math.Min(days, previousEnd.Day) - 1));
        }

        return (from.AddDays(-days), from.AddDays(-1));
    }

    internal static bool HasCoverage(IReadOnlyList<ZInAccount> accounts, DateTime from, DateTime to)
    {
        return accounts.Count > 0 && accounts.All(account =>
        {
            var ranges = account.StatementCoverage.Select(range => (From: range.From.Date, To: range.To.Date)).ToList();
            if (account.StatementFromDate.HasValue && account.StatementToDate.HasValue)
            {
                ranges.Add((account.StatementFromDate.Value.Date, account.StatementToDate.Value.Date));
            }

            var next = from.Date;
            foreach (var range in ranges.OrderBy(range => range.From))
            {
                if (range.To < next)
                {
                    continue;
                }

                if (range.From > next)
                {
                    return false;
                }

                next = range.To.AddDays(1);
                if (next > to.Date)
                {
                    return true;
                }
            }

            return false;
        });
    }

    internal static decimal? Percent(decimal current, decimal previous)
    {
        return previous == 0 ? null : decimal.Round((current - previous) / Math.Abs(previous) * 100, 1);
    }

    internal static string Money(decimal amount)
    {
        return "R" + Math.Abs(amount).ToString("N2", CultureInfo.GetCultureInfo("en-ZA"));
    }

    internal static InsightAnalysis Analyse(ZInTransactionQueryResult current, ZInTransactionQueryResult previous,
        InsightPeriod period, InsightPeriod comparison, bool comparable)
    {
        var movement = Movement(current, period);
        var prior = comparable ? Movement(previous, comparison) : null;
        var categories = Categories(current, previous, comparable);
        var findings = new List<InsightFinding>();

        if (movement != null && period.Complete && movement.Net < 0)
        {
            var explanation = $"Recorded spending, including fees, exceeded income by {Money(movement.Net)}.";
            if (prior != null)
            {
                var income = movement.Income - prior.Income;
                var spend = movement.Spending - prior.Spending;
                explanation += $" Income changed by {Signed(income)} and spending by {Signed(spend)} compared with the previous period.";
                var contributor = categories.Where(row => row.Flow == "moneyOut" && row.Change > 0).OrderByDescending(row => row.Change).FirstOrDefault();
                var incomeContributor = categories.Where(row => row.Flow == "moneyIn" && row.Change < 0).OrderBy(row => row.Change).FirstOrDefault();
                if (income < 0 && incomeContributor != null)
                {
                    explanation += $" {Label(incomeContributor.Name)} accounted for {Money(incomeContributor.Change!.Value)} less recorded income.";
                    var once = incomeContributor.Merchants.FirstOrDefault(merchant => merchant.PreviousCount == 1 && merchant.Count == 0);
                    if (once != null)
                    {
                        explanation += $" The previous period included one payment of {Money(once.PreviousAmount)} from {once.Name}, with no corresponding recorded payment this period.";
                    }
                }
                if (spend > 0 && contributor != null)
                {
                    explanation += $" {Label(contributor.Name)} contributed {Money(contributor.Change!.Value)} to the increase in payments.";
                }
            }

            findings.Add(Finding("cash-shortfall", "Cash flow", "Spending exceeded income", explanation,
                -movement.Net, movement.Spending, movement.Income, "risk", 3, period, "spending", null));
        }

        if (movement != null && prior != null)
        {
            AddChange("spending", "Spending", movement.Spending, prior.Spending, false, "moneyOut", categories, period, findings);
            AddChange("income", "Income", movement.Income, prior.Income, true, "moneyIn", categories, period, findings);
            AddChange("fees", "Bank fees", movement.Fees, prior.Fees, false, "fees", categories, period, findings);
            var netChange = movement.Net - prior.Net;
            if (Math.Abs(netChange) >= 100 && Math.Abs(movement.Spending - prior.Spending) < 100 &&
                Math.Abs(movement.Income - prior.Income) < 100)
            {
                findings.Add(Finding("cash-change", "Cash flow", netChange > 0 ? "Your recorded cash flow improved" : "Your recorded cash flow declined",
                    $"Net movement changed from {Signed(prior.Net)} to {Signed(movement.Net)}.",
                    Math.Abs(netChange), movement.Net, prior.Net, netChange > 0 ? "positive" : "risk", 1, period, "spending"));
            }

            foreach (var row in categories.Where(row => row.Flow == "moneyOut" && row.Previous.HasValue))
            {
                // Category explanations remain available in drill-downs; don't repeat the
                // biggest contributor to an already-ranked spending change.
                var repeat = row.Merchants.FirstOrDefault(merchant => merchant.Count >= 1 && merchant.PreviousCount >= 1 &&
                    merchant.Amount - merchant.PreviousAmount >= 100 &&
                    merchant.Amount / merchant.Count > merchant.PreviousAmount / merchant.PreviousCount * 1.2m);
                if (repeat != null)
                {
                    findings.Add(Finding("repeat-payment", "Spending behaviour", $"Repeat payments to {repeat.Name} cost more",
                        $"Average payment increased from {Money(repeat.PreviousAmount / repeat.PreviousCount)} to {Money(repeat.Amount / repeat.Count)}.",
                        repeat.Amount - repeat.PreviousAmount, repeat.Amount, repeat.PreviousAmount, "risk", 1, period, "category", row.Name));
                }

                var unusual = row.Merchants.FirstOrDefault(merchant => merchant.Count == 1 && merchant.PreviousCount == 0 &&
                    merchant.Amount >= Math.Max(250m, prior.Spending * 0.1m));
                if (unusual != null)
                {
                    findings.Add(Finding("new-expense", "Spending behaviour", $"A large payment to {unusual.Name}",
                        $"One payment of {Money(unusual.Amount)} was recorded; none to this name was recorded in the comparison period.",
                        unusual.Amount, unusual.Amount, 0, "neutral", 1, period, "category", row.Name));
                }
            }
        }

        if (movement != null && movement.Spending > 0 && period.Complete)
        {
            var top = categories.Where(row => row.Flow == "moneyOut" && row.Current > 0).OrderByDescending(row => row.Current).FirstOrDefault();
            if (top != null && top.Current / movement.Spending >= 0.3m)
            {
                findings.Add(Finding("concentration", "Spending behaviour", $"{Label(top.Name)} is your largest spending category",
                    $"It accounted for {top.Current / movement.Spending:P0} of recorded spending, including fees.",
                    top.Current, top.Current, null, "neutral", 0, period, "category", top.Name));
            }
        }

        if (movement != null && period.Complete && movement.Spending > 0)
        {
            var merchants = FlowTransactions(current.Transactions, "moneyOut").GroupBy(Name)
                .Select(group => (Name: group.Key, Amount: group.Sum(row => row.MoneyOut ?? 0m)))
                .OrderByDescending(item => item.Amount).ToArray();
            if (merchants.Length > 0 && merchants[0].Amount / movement.Spending >= 0.35m)
            {
                var largest = merchants[0];
                findings.Add(Finding("merchant-concentration", "Spending behaviour", $"{largest.Name} accounts for a large share of spending",
                    $"Transactions with this recorded description or name accounted for {largest.Amount / movement.Spending:P0} of spending.",
                    largest.Amount, largest.Amount, null, "neutral", 0, period, "spending"));
            }
        }

        if (movement != null && prior != null && !findings.Any(item => item.Type == "spending-change"))
        {
            var count = CountPayments(FlowTransactions(current.Transactions, "moneyOut"));
            var previousCount = CountPayments(FlowTransactions(previous.Transactions, "moneyOut"));
            if (count > 0 && previousCount > 0 && Math.Abs(count - previousCount) >= 3 && Math.Abs(count - previousCount) >= previousCount * 0.25m)
            {
                var previousAverage = (prior.Spending - prior.Fees) / previousCount;
                var average = (movement.Spending - movement.Fees) / count;
                findings.Add(Finding("payment-frequency", "Spending behaviour", $"You made {(count > previousCount ? "more" : "fewer")} payments",
                    $"You recorded {count} payments compared with {previousCount}. Average payment changed from {Money(previousAverage)} to {Money(average)}.",
                    Math.Abs(count - previousCount) * previousAverage, average, previousAverage, "neutral", 1, period, "spending"));
            }
        }

        return new InsightAnalysis(movement, prior, categories, findings);
    }

    private static InsightMovement? Movement(ZInTransactionQueryResult result, InsightPeriod period)
    {
        if (!period.HasRecords && !period.Complete)
        {
            return null;
        }

        decimal Total(string name) => result.Summaries.FirstOrDefault(summary => summary.Name == name)?.Total ?? 0;
        var income = Total("Money in");
        var fees = Total("Fees");
        var spending = Total("Money out") + fees;
        return new InsightMovement(income, spending, fees, Total("Net movement"), income > 0 ? decimal.Round(spending / income * 100, 1) : null);
    }

    private static IReadOnlyList<InsightCategory> Categories(ZInTransactionQueryResult current,
        ZInTransactionQueryResult previous, bool comparable)
    {
        var rows = new List<InsightCategory>();
        foreach (var (flow, summary) in new[] { ("moneyOut", "Money out"), ("moneyIn", "Money in"), ("fees", "Fees") })
        {
            var now = current.Summaries.FirstOrDefault(item => item.Name == summary)?.Items
                .ToDictionary(item => item.Name, item => item.Amount) ?? new Dictionary<string, decimal>();
            var before = comparable
                ? previous.Summaries.FirstOrDefault(item => item.Name == summary)?.Items.ToDictionary(item => item.Name, item => item.Amount)
                    ?? new Dictionary<string, decimal>()
                : new Dictionary<string, decimal>();
            var currentRows = FlowTransactions(current.Transactions, flow).ToLookup(item => item.Category);
            var previousRows = comparable ? FlowTransactions(previous.Transactions, flow).ToLookup(item => item.Category) :
                Array.Empty<ZInTransaction>().ToLookup(item => item.Category);
            foreach (var category in now.Keys.Union(before.Keys).OrderBy(name => name, StringComparer.Ordinal))
            {
                var amount = now.GetValueOrDefault(category);
                var pastAmount = before.GetValueOrDefault(category);
                var records = currentRows[category].ToArray();
                var oldRecords = previousRows[category].ToArray();
                var count = CountPayments(records);
                var pastCount = CountPayments(oldRecords);
                decimal? average = count > 0 ? amount / count : null;
                decimal? pastAverage = comparable && pastCount > 0 ? pastAmount / pastCount : null;
                decimal? frequency = comparable && pastAverage.HasValue ? (count - pastCount) * pastAverage : null;
                decimal? averageImpact = frequency.HasValue ? amount - pastAmount - frequency.Value : null;
                var merchants = records.Concat(oldRecords).Select(Name).Distinct(StringComparer.Ordinal)
                    .Select(name =>
                    {
                        var currentMerchant = records.Where(item => Name(item) == name).ToArray();
                        var priorMerchant = oldRecords.Where(item => Name(item) == name).ToArray();
                        return new InsightMerchant(name, currentMerchant.Sum(item => Amount(item, flow)), CountPayments(currentMerchant),
                            priorMerchant.Sum(item => Amount(item, flow)), CountPayments(priorMerchant));
                    })
                    .OrderByDescending(item => Math.Max(Math.Abs(item.Amount), Math.Abs(item.Amount - item.PreviousAmount)))
                    .ThenBy(item => item.Name, StringComparer.Ordinal)
                    .Take(50).ToArray();
                var explanation = comparable
                    ? $"{count} recorded payments compared with {pastCount} previously."
                    : "Comparison unavailable until both periods have sufficient imported data.";
                if (average.HasValue && pastAverage.HasValue)
                {
                    explanation += $" Average changed from {Money(pastAverage.Value)} to {Money(average.Value)}.";
                }

                rows.Add(new InsightCategory(category, flow, amount, comparable ? pastAmount : null, comparable ? amount - pastAmount : null,
                    comparable ? Percent(amount, pastAmount) : null, count, comparable ? pastCount : null, average, pastAverage,
                    frequency, averageImpact, merchants, explanation));
            }
        }

        return rows.OrderByDescending(row => Math.Abs(row.Current)).ThenBy(row => row.Name, StringComparer.Ordinal).ToArray();
    }

    private static int CountPayments(IEnumerable<ZInTransaction> rows)
    {
        return rows.Select(item => (item.Provider, item.AccountNumber, Id: item.ParentTransactionId ?? item.Id)).Distinct().Count();
    }

    internal static IEnumerable<ZInTransaction> FlowTransactions(IEnumerable<ZInTransaction> source, string flow)
    {
        var records = source.ToArray();
        var excludedFeeParents = records.Where(row => row.IsMatchedInternalTransfer && row.ParentTransactionId.HasValue)
            .Select(row => (row.Provider, row.AccountNumber, Id: row.ParentTransactionId!.Value)).ToHashSet();
        return records.Where(row => !row.IsMatchedInternalTransfer && Amount(row, flow) != 0 &&
            (flow == "fees" ? !row.ParentTransactionId.HasValue && !excludedFeeParents.Contains((row.Provider, row.AccountNumber, row.Id)) : row.IsReportable));
    }

    private static decimal Amount(ZInTransaction item, string flow)
    {
        return (flow == "moneyIn" ? item.MoneyIn : flow == "fees" ? item.Fee : item.MoneyOut) ?? 0;
    }

    internal static string Name(ZInTransaction item)
    {
        return string.IsNullOrWhiteSpace(item.NameOverride) ? item.Description : item.NameOverride;
    }

    private static string Label(string category)
    {
        return string.IsNullOrWhiteSpace(category) ? "Uncategorised" : category;
    }

    private static string Signed(decimal amount)
    {
        return (amount < 0 ? "-" : amount > 0 ? "+" : "") + Money(amount);
    }

    private static bool Significant(decimal change, decimal baseline)
    {
        return Math.Abs(change) >= 100 && (Math.Abs(change) >= 1000 || baseline == 0 || Math.Abs(change / baseline) >= 0.1m);
    }

    private static void AddChange(string type, string category, decimal current, decimal previous, bool increasePositive, string flow,
        IReadOnlyList<InsightCategory> categories, InsightPeriod period, List<InsightFinding> findings)
    {
        var change = current - previous;
        if (!Significant(change, previous))
        {
            return;
        }

        var contributors = categories.Where(row => row.Flow == flow && row.Change.HasValue && Math.Sign(row.Change.Value) == Math.Sign(change))
            .OrderByDescending(row => Math.Abs(row.Change!.Value)).ToArray();
        var explanation = $"Recorded {category.ToLowerInvariant()} changed from {Money(previous)} to {Money(current)}.";
        var main = contributors.FirstOrDefault();
        if (main != null)
        {
            explanation += $" {Label(main.Name)} contributed {Money(main.Change!.Value)} of the {(change > 0 ? "increase" : "decrease")}. {main.Explanation}";
        }

        findings.Add(Finding(type + "-change", category, $"{category} {(change > 0 ? "rose" : "fell")} by {Money(change)}",
            explanation, Math.Abs(change), current, previous, (change > 0) == increasePositive ? "positive" : "risk", 2, period,
            type == "fees" ? "fees" : type, main?.Name));
    }

    internal static InsightFinding Finding(string type, string category, string title, string explanation,
        decimal impact, decimal? current, decimal? previous, string sentiment, int urgency, InsightPeriod period,
        string destination, string? categoryName = null, int? itemId = null, int? budgetId = null, DateTime? budgetMonth = null,
        bool projection = false, string reliability = "reported")
    {
        var percent = current.HasValue && previous.HasValue ? Percent(current.Value, previous.Value) : null;
        // Logarithmic monetary weighting makes high-value events dominate without drowning out urgency.
        var priority = (decimal)Math.Log10(1 + (double)Math.Abs(impact)) * 10 + urgency * 7
            + Math.Min(Math.Abs(percent ?? 0), 100) / 10 + (sentiment == "risk" ? 3 : sentiment == "positive" ? 2 : 0)
            - (projection ? 8 : 0) - (reliability == "limited" ? 12 : 0);
        return new InsightFinding(type, category, title, explanation, impact, current, previous, percent,
            sentiment, priority, reliability, period, destination, categoryName, itemId, budgetId, budgetMonth, projection);
    }

    internal static IReadOnlyList<InsightFinding> Rank(IEnumerable<InsightFinding> source)
    {
        var candidates = source.ToArray();
        var mostRecent = candidates.Length == 0 ? DateTime.MinValue : candidates.Max(item => item.Period.To);
        var ranked = candidates.Select(item => item with
            {
                Priority = item.Priority - Math.Min(15, Math.Max(0, (mostRecent - item.Period.To).Days) / 7m)
            }).OrderByDescending(item => item.Priority).ThenBy(item => item.Type, StringComparer.Ordinal)
            .ThenBy(item => item.CategoryName, StringComparer.Ordinal).ThenBy(item => item.ItemId).ToArray();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<InsightFinding>();
        foreach (var item in ranked)
        {
            var key = item.Destination == "category" || item.Type == "spending-change"
                ? "spending:" + item.CategoryName
                : item.Type.StartsWith("budget-", StringComparison.Ordinal) && item.ItemId.HasValue
                    ? "budget:" + item.ItemId : item.Type + ":" + item.ItemId;
            if (seen.Add(key))
            {
                result.Add(item);
            }
        }

        return result;
    }
}
