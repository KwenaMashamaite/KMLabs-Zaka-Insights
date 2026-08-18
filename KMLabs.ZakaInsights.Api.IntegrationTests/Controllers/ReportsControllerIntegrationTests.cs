using System.Net;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.DTOs.Budgets;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

[TestFixture]
[NonParallelizable]
internal sealed class ReportsControllerIntegrationTests : AuthenticatedIntegrationTestBase
{
    private RecordingBudgetService BudgetService =>
        Factory.GetTestService<RecordingBudgetService>();

    [Test]
    public async Task GetBudgetReport_UsesBudgetServiceAndReturnsCalculatedReport()
    {
        using var request = AuthorizedRequest(
            HttpMethod.Get,
            "/api/reports/budgets?budgetPeriodId=41&budgetMonth=2026-07-01&includeHistory=true");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await ReadAsync<BudgetReport>(response);
        var reportItem = body.Data!.SelectedPeriodItems.Single();
        var historyRow = body.Data.History.Single();

        Assert.Multiple(() =>
        {
            Assert.That(body.Message, Is.EqualTo("Budget report retrieved successfully."));
            Assert.That(body.Data.SelectedPeriodId, Is.EqualTo(41));
            Assert.That(body.Data.SelectedPeriodMonth, Is.EqualTo(new DateTime(2026, 7, 1)));
            Assert.That(body.Data.HistoryTotalCount, Is.EqualTo(1));
            Assert.That(reportItem.BudgetItemId, Is.EqualTo(71));
            Assert.That(reportItem.Name, Is.EqualTo("Groceries"));
            Assert.That(reportItem.Target, Is.EqualTo(4_500m));
            Assert.That(reportItem.Spent, Is.EqualTo(2_125.75m));
            Assert.That(reportItem.Variance, Is.EqualTo(-2_374.25m));
            Assert.That(reportItem.Status, Is.EqualTo(BudgetReportStatus.Underspending));
            Assert.That(historyRow.BudgetId, Is.EqualTo(41));
            Assert.That(historyRow.Target, Is.EqualTo(4_500m));
            Assert.That(historyRow.Spent, Is.EqualTo(2_125.75m));
            Assert.That(historyRow.BudgetCount, Is.EqualTo(1));
            Assert.That(historyRow.Status, Is.EqualTo(BudgetReportStatus.Underspending));
        });
    }

    [Test]
    public async Task GetBudgetReport_WithoutAccessToken_ReturnsUnauthorized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/reports/budgets");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task GetBudgetReport_ExcludesSystemGeneratedBudgetItems()
    {
        var reportableItem = BudgetService.BudgetItems.Single();
        BudgetService.ReplaceBudgetItems(
        [
            reportableItem,
            reportableItem with
            {
                Id = 72,
                Name = "Unallocated transactions",
                Amount = 10_000m,
                SpentAmount = 10_000m,
                IsSystemGenerated = true
            }
        ]);

        using var request = AuthorizedRequest(
            HttpMethod.Get,
            "/api/reports/budgets?budgetPeriodId=41&budgetMonth=2026-07-01");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var report = (await ReadAsync<BudgetReport>(response)).Data!;
        Assert.That(report.SelectedPeriodItems.Select(item => item.Name),
            Is.EqualTo(["Groceries"]));
    }
}
