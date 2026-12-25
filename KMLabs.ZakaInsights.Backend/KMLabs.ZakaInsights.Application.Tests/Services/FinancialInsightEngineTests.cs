using System.Text.Json;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Insights;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class FinancialInsightEngineTests
{
    private static readonly DateTime Start = new(2026, 12, 1);
    private static readonly DateTime End = new(2026, 12, 23);
    private static readonly InsightPeriod Current = new(Start, End, true, true);
    private static readonly InsightPeriod Prior = new(Start.AddMonths(-1), End.AddMonths(-1), true, true);

    [Test]
    public void PreviousPeriod_PartialMonth_UsesEqualElapsedDays()
    {
        Assert.That(FinancialInsightEngine.PreviousPeriod(Start, End), Is.EqualTo((Start.AddMonths(-1), End.AddMonths(-1))));
    }

    [Test]
    public void PreviousPeriod_CustomRange_UsesAdjacentEqualRange()
    {
        var start = new DateTime(2026, 12, 5);
        var end = new DateTime(2026, 12, 9);
        Assert.That(FinancialInsightEngine.PreviousPeriod(start, end), Is.EqualTo((start.AddDays(-5), start.AddDays(-1))));
    }

    [Test]
    public void PreviousPeriod_FullMonth_UsesWholePreviousCalendarMonth()
    {
        Assert.That(FinancialInsightEngine.PreviousPeriod(Start, Start.AddMonths(1).AddDays(-1)),
            Is.EqualTo((Start.AddMonths(-1), Start.AddDays(-1))));
    }

    [Test]
    public void HasCoverage_AdjacentStatementRanges_ProvesCoverageWithoutCalendarMonthAssumptions()
    {
        var account = Account() with { StatementCoverage = [new(Start.AddDays(-5), Start.AddDays(12)), new(Start.AddDays(13), End)] };
        Assert.That(FinancialInsightEngine.HasCoverage([account], Start, End), Is.True);
        Assert.That(FinancialInsightEngine.HasCoverage([account with { StatementCoverage = [new(Start, Start.AddDays(10)), new(Start.AddDays(12), End)] }], Start, End), Is.False);
    }

    [Test]
    public void HasCoverage_StatementMonthOnly_DoesNotProveCoverage()
    {
        Assert.That(FinancialInsightEngine.HasCoverage([Account()], Start, End), Is.False);
        Assert.That(FinancialInsightEngine.HasCoverage([], Start, End), Is.False);
    }

    [Test]
    public void StatementCoverage_InternalEvidence_DoesNotChangeExistingAccountJson()
    {
        var account = Account() with { StatementCoverage = [new StatementCoverageRange(Start, End)] };
        Assert.That(JsonSerializer.Serialize(account), Does.Not.Contain("StatementCoverage"));
    }

    [Test]
    public void Analyse_FuelFrequencyAndAverage_ReconcilesExactly()
    {
        var current = Process(Enumerable.Range(1, 6).Select(id => Transaction(id, "Fuel", 515)).ToArray());
        var previous = Process(Enumerable.Range(1, 4).Select(id => Transaction(id, "Fuel", 540)).ToArray());
        var result = FinancialInsightEngine.Analyse(current, previous, Current, Prior, true);
        var fuel = result.Categories.Single(row => row.Name == "Fuel");
        Assert.Multiple(() =>
        {
            Assert.That(fuel.Current, Is.EqualTo(3090m));
            Assert.That(fuel.Previous, Is.EqualTo(2160m));
            Assert.That(fuel.Change, Is.EqualTo(930m));
            Assert.That(fuel.Count, Is.EqualTo(6));
            Assert.That(fuel.PreviousCount, Is.EqualTo(4));
            Assert.That(fuel.FrequencyImpact, Is.EqualTo(1080m));
            Assert.That(fuel.AverageImpact, Is.EqualTo(-150m));
            Assert.That(fuel.FrequencyImpact + fuel.AverageImpact, Is.EqualTo(fuel.Change));
            Assert.That(result.Findings.Any(item => item.Type == "spending-change" && item.CategoryName == "Fuel"), Is.True);
        });
    }

    [Test]
    public void Analyse_SplitsTransfersAndFees_UsesCanonicalReportableAmounts()
    {
        var parent = Transaction(1, "Original", 100) with { IsSplitParent = true, Fee = 5m };
        var food = Transaction(2, "Food", 40) with { ParentTransactionId = 1 };
        var home = Transaction(3, "Home", 60) with { ParentTransactionId = 1 };
        var transferOut = Transaction(4, "Transfer", 500) with { IsMatchedInternalTransfer = true, IsMatchedCrossBankTransfer = true };
        var transferIn = Transaction(5, "Transfer", 0) with { MoneyIn = 500, IsMatchedInternalTransfer = true };
        var salary = Transaction(6, "Salary", 0) with { MoneyIn = 300 };
        var current = Process([parent, food, home, transferOut, transferIn, salary]);
        var result = FinancialInsightEngine.Analyse(current, Process([]), Current, Prior, true);
        Assert.Multiple(() =>
        {
            Assert.That(result.Current!.Income, Is.EqualTo(300));
            Assert.That(result.Current.Spending, Is.EqualTo(105));
            Assert.That(result.Current.Fees, Is.EqualTo(5));
            Assert.That(result.Current.Net, Is.EqualTo(195));
            Assert.That(result.Categories.Where(row => row.Flow == "moneyOut").Sum(row => row.Current), Is.EqualTo(100));
            Assert.That(result.Categories.Where(row => row.Flow == "fees").Sum(row => row.Current), Is.EqualTo(5));
            Assert.That(result.Categories.Any(row => row.Name == "Transfer"), Is.False);
        });
    }

    [Test]
    public void Analyse_SameSplitParentIdAcrossBanks_DoesNotRemoveUnrelatedFee()
    {
        var parent = Transaction(1, "Original", 100) with { IsSplitParent = true, Fee = 5m };
        var child = Transaction(2, "Transfer", 100) with { ParentTransactionId = 1, IsMatchedInternalTransfer = true };
        var otherBank = Transaction(1, "Fees", 0) with { Provider = "discovery", Fee = 12m };
        var result = FinancialInsightEngine.Analyse(Process([parent, child, otherBank]), Process([]), Current, Prior, true);
        Assert.That(result.Current!.Fees, Is.EqualTo(12m));
        Assert.That(result.Categories.Single(row => row.Flow == "fees").Current, Is.EqualTo(12m));
    }

    [Test]
    public void Analyse_IncompleteComparison_DoesNotInventZeroBaselineOrShortfall()
    {
        var current = Process([Transaction(1, "Fuel", 300)]);
        var missing = new InsightPeriod(Start, End, false, false);
        var result = FinancialInsightEngine.Analyse(current, Process([]), missing with { HasRecords = true }, missing, false);
        Assert.Multiple(() =>
        {
            Assert.That(result.Current!.Spending, Is.EqualTo(300));
            Assert.That(result.Previous, Is.Null);
            Assert.That(result.Categories.Single().Previous, Is.Null);
            Assert.That(result.Findings, Is.Empty);
            Assert.That(FinancialInsightEngine.Analyse(Process([]), Process([]), missing, missing, false).Current, Is.Null);
        });
    }

    [Test]
    public void Analyse_CoveredZeroBaseline_ReportsChangeWithoutPercentage()
    {
        var result = FinancialInsightEngine.Analyse(Process([Transaction(1, "Food", 300)]), Process([]), Current, Prior with { HasRecords = false }, true);
        Assert.That(result.Previous!.Spending, Is.Zero);
        Assert.That(result.Categories.Single().PercentChange, Is.Null);
        Assert.That(result.Categories.Single().Previous, Is.Zero);
        Assert.That(result.Findings.Any(item => item.Type == "cash-shortfall"), Is.True);
    }

    [Test]
    public void Rank_DuplicateSpendingEvents_UsesHighestImpactAndStableOrder()
    {
        var lower = FinancialInsightEngine.Finding("new-expense", "Spending", "Fuel", "One payment", 200, 200, 0, "risk", 1, Current, "category", "Fuel");
        var higher = FinancialInsightEngine.Finding("spending-change", "Spending", "Spending rose", "Fuel drove change", 2000, 2500, 500, "risk", 3, Current, "spending", "Fuel");
        var positive = FinancialInsightEngine.Finding("savings-near", "Savings", "Goal", "Almost there", 400, 900, 1000, "positive", 2, Current, "savings");
        var ranked = FinancialInsightEngine.Rank([lower, positive, higher]);
        Assert.That(ranked, Has.Count.EqualTo(2));
        Assert.That(ranked[0].Type, Is.EqualTo(higher.Type));
        Assert.That(ranked[1].Sentiment, Is.EqualTo("positive"));
    }

    private static ZInAccount Account() => new("capitec", "test", "Savings", ZInAccountKind.Savings, "Test", 100, 50, 100,
        Start.AddDays(20), End, null, null, null, null, null, null, [Start], []);

    private static ZInTransaction Transaction(int id, string category, decimal moneyOut) =>
        new("capitec", id, "test", Start, "Merchant", "Merchant", null, category, category, null, null, moneyOut, null, null, null, null);

    private static ZInTransactionQueryResult Process(IReadOnlyList<ZInTransaction> rows) =>
        FinancialTransactionQueryProcessor.Process(rows, new ZInTransactionFilter());
}
