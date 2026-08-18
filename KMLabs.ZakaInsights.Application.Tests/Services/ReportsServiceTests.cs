using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DTOs.Budgets;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class ReportsServiceTests
{
    private IBudgetService _budgetService = null!;
    private ReportsService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _budgetService = Substitute.For<IBudgetService>();
        _service = new ReportsService(_budgetService);
    }

    [Test]
    public async Task GetBudgetReportAsync_WithoutHistory_LoadsOnlySelectedPeriodSummaries()
    {
        var period = CreatePeriod(41, new DateTime(2026, 7, 1));
        _budgetService.GetBudgetPeriodsAsync(Arg.Any<CancellationToken>())
            .Returns([period]);
        _budgetService.GetBudgetItemSpendSummariesAsync(
                period.Month,
                period.Month,
                Arg.Any<CancellationToken>())
            .Returns([CreateSummary(period, 71, 4_500m, 2_125.75m)]);

        var result = await _service.GetBudgetReportAsync(
            period.Id,
            period.Month,
            includeHistory: false,
            historyOffset: 0,
            historyLimit: 12);

        Assert.Multiple(() =>
        {
            Assert.That(result.Periods, Is.EqualTo(new[] { period }));
            Assert.That(result.SelectedPeriodItems, Has.Count.EqualTo(1));
            Assert.That(result.SelectedPeriodItems[0].Spent, Is.EqualTo(2_125.75m));
            Assert.That(result.History, Is.Empty);
            Assert.That(result.HistoryTotalCount, Is.EqualTo(1));
        });
        await _budgetService.Received(1).GetBudgetItemSpendSummariesAsync(
            period.Month,
            period.Month,
            Arg.Any<CancellationToken>());
        await _budgetService.DidNotReceive().GetBudgetsAsync(Arg.Any<CancellationToken>());
        await _budgetService.DidNotReceive().GetBudgetItemsAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetBudgetReportAsync_WithHistory_ReturnsRequestedBoundedPage()
    {
        var periods = Enumerable.Range(0, 30)
            .Select(index => CreatePeriod(100 + index, new DateTime(2026, 8, 1).AddMonths(-index)))
            .ToList();
        var summaries = periods
            .Select(period => CreateSummary(period, 1_000 + period.Id, 1_000m, 900m))
            .ToList();
        _budgetService.GetBudgetPeriodsAsync(Arg.Any<CancellationToken>())
            .Returns(periods);
        _budgetService.GetBudgetItemSpendSummariesAsync(
                Arg.Any<DateTime>(),
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var fromMonth = call.ArgAt<DateTime>(0);
                var toMonth = call.ArgAt<DateTime>(1);
                return summaries
                    .Where(item => item.BudgetMonth.Date >= fromMonth.Date)
                    .Where(item => item.BudgetMonth.Date <= toMonth.Date)
                    .ToList();
            });

        var result = await _service.GetBudgetReportAsync(
            periods[0].Id,
            periods[0].Month,
            includeHistory: true,
            historyOffset: 12,
            historyLimit: 12);

        Assert.Multiple(() =>
        {
            Assert.That(result.History, Has.Count.EqualTo(12));
            Assert.That(result.HistoryTotalCount, Is.EqualTo(30));
            Assert.That(result.History[0].BudgetId, Is.EqualTo(periods[12].Id));
            Assert.That(result.History[^1].BudgetId, Is.EqualTo(periods[23].Id));
            Assert.That(result.SelectedPeriodItems, Has.Count.EqualTo(1));
        });
        await _budgetService.Received().GetBudgetItemSpendSummariesAsync(
            periods[23].Month,
            periods[12].Month,
            Arg.Any<CancellationToken>());
    }

    private static BudgetPeriodInfo CreatePeriod(int id, DateTime month)
    {
        var start = month.AddMonths(-1).AddDays(24);
        return new BudgetPeriodInfo(id, month, start, month.AddDays(23));
    }

    private static BudgetItemSpendSummary CreateSummary(
        BudgetPeriodInfo period,
        int budgetItemId,
        decimal target,
        decimal spent)
    {
        return new BudgetItemSpendSummary(
            budgetItemId,
            period.Id,
            period.Month,
            "Groceries",
            target,
            spent,
            false,
            "Groceries");
    }
}
