using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Insights;
using KMLabs.ZakaInsights.DTOs.Loans;
using KMLabs.ZakaInsights.DTOs.Loans.CreditCards;
using KMLabs.ZakaInsights.DTOs.Savings;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class FinancialInsightsServiceTests
{
    private static readonly DateTime Start = new(2026, 12, 1);
    private static readonly DateTime End = new(2026, 12, 23);
    private readonly IFinancialDataService _financial = Substitute.For<IFinancialDataService>();
    private readonly IBudgetService _budget = Substitute.For<IBudgetService>();
    private readonly ISavingsService _savings = Substitute.For<ISavingsService>();
    private readonly ILoanService _loans = Substitute.For<ILoanService>();

    [SetUp]
    public void SetUp()
    {
        _financial.ClearReceivedCalls();
        _financial.GetAccountsAsync(Arg.Any<CancellationToken>()).Returns([
            new ZInAccount("capitec", "owned", "Transaction", ZInAccountKind.Transactional, "Cash", 1000, null, null, Start, End,
                null, null, null, null, null, null, [Start], []),
            new ZInAccount("discovery", "other", "Savings", ZInAccountKind.Savings, "Savings", 2000, null, null, Start, End,
                null, null, null, null, null, null, [Start], [])
        ]);
        _financial.QueryTransactionsAsync(Arg.Any<ZInMultiProviderTransactionQueryRequest>(), Arg.Any<CancellationToken>())
            .Returns(FinancialTransactionQueryProcessor.Process([], new ZInTransactionFilter()));
        _budget.GetBudgetPeriodOptionsAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<BudgetPeriodOption>());
        _savings.GetGoalsAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<SavingsGoal>());
        _savings.GetGoalsAsOfAsync(Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<SavingsGoal>());
        _loans.GetOverviewAsync(Arg.Any<CancellationToken>()).Returns(new ZInLoanOverview(0, []));
        _loans.GetCreditCardOverviewAsync(Arg.Any<CancellationToken>()).Returns(new ZInCreditCardOverview(0, 0, 0, 0, []));
    }

    [Test]
    public async Task GetAsync_SelectedAccount_QueriesOnlyOwnedScopeAndSeparatesAllAccountBalances()
    {
        var service = Create();
        var result = await service.GetAsync(new InsightRequest(Start, End, ["capitec"], [new("capitec", "owned")], new() { Category = "Fuel" }));
        Assert.Multiple(() =>
        {
            Assert.That(result.AccountCount, Is.EqualTo(1));
            Assert.That(result.AllAccounts, Is.False);
            Assert.That(result.Position.Cash, Is.EqualTo(1000));
            Assert.That(result.Position.Savings, Is.EqualTo(2000));
            Assert.That(result.Position.Net, Is.EqualTo(3000));
            Assert.That(result.Movement!.Income, Is.Zero);
            Assert.That(result.PreviousMovement, Is.Null);
        });
        await _financial.Received(1).QueryTransactionsAsync(Arg.Is<ZInMultiProviderTransactionQueryRequest>(request =>
            request.Queries.Count == 1 && request.Queries[0].Provider == "capitec" &&
            request.Queries[0].Filter.AccountNumbers!.SequenceEqual(new[] { "owned" }) &&
            request.Queries[0].Filter.Category == "Fuel" && request.Queries[0].Filter.FromDate == Start &&
            request.Queries[0].Filter.ToDate!.Value.Date == End), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetAsync_UnknownAccount_DoesNotQueryBankRecords()
    {
        var result = await Create().GetAsync(new InsightRequest(Start, End, [], [new("capitec", "not-owned")], null));
        Assert.That(result.AccountCount, Is.Zero);
        Assert.That(result.Movement, Is.Null);
        await _financial.DidNotReceive().QueryTransactionsAsync(Arg.Any<ZInMultiProviderTransactionQueryRequest>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public void GetAsync_InvalidPeriod_RejectsBeforeReadingAccounts()
    {
        Assert.ThrowsAsync<ArgumentException>(async () => await Create().GetAsync(new InsightRequest(End, Start, [], [], null)));
    }

    [Test]
    public async Task GetTransactionsAsync_MerchantAndCategory_ReturnsOnlyContributingPage()
    {
        var items = Enumerable.Range(1, 60).Select(id => new ZInTransaction("capitec", id, "owned", Start, "Merchant", "Merchant", null,
            "Food", "Food", null, null, 20, null, null, null, null)).ToList();
        items.Add(items[0] with { Id = 61, IsMatchedInternalTransfer = true });
        items.Add(items[0] with { Id = 62, Category = "Other" });
        _financial.QueryTransactionsAsync(Arg.Any<ZInMultiProviderTransactionQueryRequest>(), Arg.Any<CancellationToken>())
            .Returns(FinancialTransactionQueryProcessor.Process(items, new ZInTransactionFilter()));
        var result = await Create().GetTransactionsAsync(new InsightTransactionRequest(new InsightRequest(Start, End, ["capitec"], [], null),
            "moneyOut", "Food", "Merchant", 50));
        Assert.Multiple(() =>
        {
            Assert.That(result.Total, Is.EqualTo(60));
            Assert.That(result.Transactions, Has.Count.EqualTo(10));
            Assert.That(result.Transactions.All(row => row.Category == "Food" && !row.IsMatchedInternalTransfer), Is.True);
        });
    }

    [Test]
    public async Task GetAsync_CurrentMonth_CapsAutomaticPeriodAtLastCoveredDay()
    {
        var result = await Create().GetAsync(new InsightRequest(Start, Start.AddMonths(1).AddDays(-1), [], [], null, true));
        Assert.That(result.Period.To, Is.EqualTo(End));
        Assert.That(result.Comparison.To, Is.EqualTo(End.AddMonths(-1)));
    }

    [Test]
    public async Task GetAsync_BudgetAndGoals_UsesActualPeriodAndDoesNotTreatUnallocatedAsPlan()
    {
        var budget = new Budget(2, 1000, 25, Start, Start, true, false, Start, Start.AddDays(-6), End, 500, 500, 2);
        var item = new BudgetItem(3, "Food", "food", 500, false, false, false, false,
            null, null, null, null, 2, Start, 1000, 500, 500, null, null, 550, -50, 4, Start, null, null, [], []);
        var unallocated = item with { Id = 4, Name = "Unallocated transactions", IsSystemGenerated = true, Amount = 999, SpentAmount = 100, TransactionCount = 2 };
        _budget.GetBudgetPeriodOptionsAsync(Arg.Any<CancellationToken>()).Returns([new BudgetPeriodOption(2, Start, Start.AddDays(-6), End, false, Start, Start)]);
        _budget.GetBudgetPeriodAsync(2, Start, Arg.Any<CancellationToken>()).Returns(budget);
        _budget.GetBudgetItemsForPeriodAsync(2, Start, Arg.Any<CancellationToken>()).Returns([item, unallocated]);
        _savings.GetGoalsAsync(Arg.Any<CancellationToken>()).Returns([
            new SavingsGoal(7, "other", "Savings", "Emergency fund", "In progress", 1000, 940, 0, null, 0, false, Start, null, Start, End.AddMonths(2), [])
        ]);
        var result = await Create().GetAsync(new InsightRequest(Start, End, [], [], null));
        var budgetFinding = result.Findings.Single(finding => finding.Type == "budget-overall");
        Assert.Multiple(() =>
        {
            Assert.That(budgetFinding.Impact, Is.EqualTo(150));
            Assert.That(budgetFinding.Previous, Is.EqualTo(500));
            Assert.That(budgetFinding.Period.From, Is.EqualTo(Start.AddDays(-6)));
            Assert.That(result.Findings.Single(finding => finding.Type == "unallocated").Impact, Is.EqualTo(100));
            Assert.That(result.Findings.Single(finding => finding.Type == "savings-near").ItemId, Is.EqualTo(7));
            Assert.That(result.Findings.Single(finding => finding.Type == "savings-near").Impact, Is.EqualTo(60));
        });
    }

    [Test]
    public async Task GetAsync_FilteredAccount_PreservesMatchFromWholeAccountScope()
    {
        var outbound = new ZInTransaction("capitec", 1, "owned", Start, "Transfer", "Transfer", null,
            "Transfer", "Transfer", null, null, 200, null, null, null, null);
        _financial.QueryTransactionsAsync(Arg.Any<ZInMultiProviderTransactionQueryRequest>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<ZInMultiProviderTransactionQueryRequest>().Queries.Count == 1
                ? FinancialTransactionQueryProcessor.Process([outbound], new ZInTransactionFilter())
                : FinancialTransactionQueryProcessor.Process([outbound with { IsMatchedInternalTransfer = true, IsMatchedCrossBankTransfer = true }], new ZInTransactionFilter()));
        var result = await Create().GetAsync(new InsightRequest(Start, End, ["capitec"], [], null));
        Assert.That(result.Movement!.Spending, Is.Zero);
        Assert.That(result.Categories, Is.Empty);
    }

    private FinancialInsightsService Create() => new(_financial, _budget, _savings, _loans, new FixedTimeProvider());

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 25, 8, 0, 0, TimeSpan.Zero);
    }
}
