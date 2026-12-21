using System.Net;
using System.Net.Http.Json;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Rules;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

[TestFixture]
[NonParallelizable]
internal sealed class BudgetsControllerIntegrationTests : AuthenticatedIntegrationTestBase
{
    private RecordingBudgetService BudgetService =>
        Factory.GetTestService<RecordingBudgetService>();

    [TestCase("GET", "/api/budgets")]
    [TestCase("GET", "/api/budgets/items")]
    [TestCase("GET", "/api/budgets/proposal?budgetMonth=2026-07-01")]
    [TestCase("GET", "/api/budgets/periods")]
    [TestCase("GET", "/api/budgets/periods/41?budgetMonth=2026-07-01")]
    [TestCase("GET", "/api/budgets/current")]
    [TestCase("GET", "/api/budgets/items/71?budgetId=41&budgetMonth=2026-07-01")]
    [TestCase("GET", "/api/budgets/items/71/history?budgetId=41&budgetMonth=2026-07-01")]
    [TestCase("POST", "/api/budgets")]
    [TestCase("PUT", "/api/budgets/41")]
    [TestCase("POST", "/api/budgets/41/finalize")]
    [TestCase("GET", "/api/budgets/rule-options")]
    [TestCase("POST", "/api/budgets/rule-options")]
    [TestCase("POST", "/api/budgets/items")]
    [TestCase("PUT", "/api/budgets/items/71")]
    [TestCase("DELETE", "/api/budgets/items/71")]
    [TestCase("GET", "/api/budgets/items/71/transactions")]
    public async Task Endpoint_WithoutAccessToken_ReturnsUnauthorized(string method, string path)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method is "POST" or "PUT")
        {
            request.Content = JsonContent.Create(new { });
        }

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task GetBudgets_ReturnsCompleteFinancialValues()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/budgets");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await ReadAsync<IReadOnlyList<Budget>>(response);
        var budget = body.Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(body.Message, Is.EqualTo("Budgets retrieved successfully."));
            Assert.That(budget.Id, Is.EqualTo(41));
            Assert.That(budget.Amount, Is.EqualTo(32_500m));
            Assert.That(budget.PayDay, Is.EqualTo(25));
            Assert.That(budget.PeriodStartDate, Is.EqualTo(new DateTime(2026, 6, 25)));
            Assert.That(budget.PeriodEndDate, Is.EqualTo(new DateTime(2026, 7, 24)));
            Assert.That(budget.AllocatedAmount, Is.EqualTo(19_250m));
            Assert.That(budget.AvailableAmount, Is.EqualTo(13_250m));
            Assert.That(budget.BudgetItemCount, Is.EqualTo(3));
            Assert.That(budget.IsCommitted, Is.True);
            Assert.That(budget.IsFinalized, Is.False);
        });
    }

    [Test]
    public async Task GetBudgetItems_ReturnsRulesComponentsAndSpendCalculations()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/budgets/items");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var item = (await ReadAsync<IReadOnlyList<BudgetItem>>(response)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(item.Name, Is.EqualTo("Groceries"));
            Assert.That(item.Amount, Is.EqualTo(4_500m));
            Assert.That(item.SpentAmount, Is.EqualTo(2_125.75m));
            Assert.That(item.RemainingAmount, Is.EqualTo(2_374.25m));
            Assert.That(item.TransactionCount, Is.EqualTo(2));
            Assert.That(item.BudgetAmount, Is.EqualTo(32_500m));
            Assert.That(item.BudgetAllocatedAmount, Is.EqualTo(19_250m));
            Assert.That(item.BudgetAvailableAmount, Is.EqualTo(13_250m));
            Assert.That(item.Rules.Single().DescriptionValue, Is.EqualTo("CHECKERS"));
            Assert.That(item.Rules.Single().DescriptionMatchType, Is.EqualTo(DescriptionMatchType.Contains));
            Assert.That(item.Components.Single().Name, Is.EqualTo("Household"));
            Assert.That(item.Components.Single().SpentAmount, Is.EqualTo(320m));
        });
    }

    [Test]
    public async Task GetBudgetPeriodOptions_ReturnsPickerDatesAndStatus()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/budgets/periods");
        using var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var period = (await ReadAsync<IReadOnlyList<BudgetPeriodOption>>(response)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(period.Id, Is.EqualTo(41));
            Assert.That(period.Month, Is.EqualTo(new DateTime(2026, 7, 1)));
            Assert.That(period.PeriodStartDate, Is.EqualTo(new DateTime(2026, 6, 25)));
            Assert.That(period.IsFinalized, Is.False);
        });
    }

    [Test]
    public async Task GetBudgetPeriod_ReturnsExactPlanningTotals()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/budgets/periods/41?budgetMonth=2026-07-01");
        using var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var period = (await ReadAsync<Budget>(response)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(period.Id, Is.EqualTo(41));
            Assert.That(period.AvailableAmount, Is.EqualTo(13_250m));
            Assert.That(period.BudgetItemCount, Is.EqualTo(3));
        });
    }

    [Test]
    public async Task GetBudgetItemsForPeriod_ExcludesAnotherBudgetWithTheSameMonth()
    {
        var item = BudgetService.BudgetItems.Single();
        BudgetService.ReplaceBudgetItems([item, item with { Id = 83, BudgetId = 43 }]);
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/budgets/items?budgetId=41&budgetMonth=2026-07-01");
        using var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await ReadAsync<IReadOnlyList<BudgetItem>>(response)).Data!.Select(value => value.Id), Is.EqualTo(new[] { 71 }));
    }

    [Test]
    public async Task GetBudgetItem_ReturnsExactItemSpend()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/budgets/items/71?budgetId=41&budgetMonth=2026-07-01");
        using var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var item = (await ReadAsync<BudgetItem>(response)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(item.Id, Is.EqualTo(71));
            Assert.That(item.SpentAmount, Is.EqualTo(2_125.75m));
            Assert.That(item.Rules, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task GetRecurringBudgetItemHistory_ReturnsTheSelectedSeries()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/budgets/items/71/history?budgetId=41&budgetMonth=2026-07-01");
        using var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await ReadAsync<IReadOnlyList<BudgetItem>>(response)).Data!.Select(item => item.Id), Is.EqualTo(new[] { 71 }));
    }

    [Test]
    public async Task GetCurrentBudgetStatus_ReturnsAnActiveBudgetEnvelope()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/budgets/current");
        using var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var status = (await ReadAsync<CurrentBudgetStatus>(response)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(status.Budget?.Id, Is.EqualTo(41));
            Assert.That(status.OffTrack, Is.False);
        });
    }

    [TestCase("/api/budgets/periods/41?budgetMonth=2026-08-01")]
    [TestCase("/api/budgets/items/71?budgetId=43&budgetMonth=2026-07-01")]
    [TestCase("/api/budgets/items/71/history?budgetId=41&budgetMonth=2026-08-01")]
    public async Task ExactReads_ReturnNotFoundForTheWrongBudgetOrMonth(string path)
    {
        using var request = AuthorizedRequest(HttpMethod.Get, path);
        using var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [TestCase("/api/budgets/periods/41")]
    [TestCase("/api/budgets/items?budgetId=41")]
    [TestCase("/api/budgets/items/71?budgetMonth=2026-07-01")]
    [TestCase("/api/budgets/items/71/history?budgetId=0&budgetMonth=2026-07-01")]
    public async Task ExactReads_RejectMissingScope(string path)
    {
        using var request = AuthorizedRequest(HttpMethod.Get, path);
        using var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task GetBudgetPeriodProposal_BindsQueryDateAndReturnsSalaryIncome()
    {
        using var request = AuthorizedRequest(
            HttpMethod.Get,
            "/api/budgets/proposal?budgetMonth=2026-08-01");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await ReadAsync<BudgetPeriodProposal>(response);
        Assert.Multiple(() =>
        {
            Assert.That(BudgetService.RequestedProposalMonth, Is.EqualTo(new DateTime(2026, 8, 1)));
            Assert.That(body.Data!.BudgetMonth, Is.EqualTo(new DateTime(2026, 8, 1)));
            Assert.That(body.Data.SalaryIncome, Is.EqualTo(28_750.50m));
        });
    }

    [Test]
    public async Task GetBudgetPeriodProposal_WhenUnavailable_ReturnsServiceErrorContract()
    {
        BudgetService.Fail(
            nameof(RecordingBudgetService.GetBudgetPeriodProposalAsync),
            "No payslip is available for this budget month.");
        using var request = AuthorizedRequest(
            HttpMethod.Get,
            "/api/budgets/proposal?budgetMonth=2026-08-01");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var body = await ReadAsync<object>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Success, Is.False);
            Assert.That(body.Message, Is.EqualTo("No payslip is available for this budget month."));
        });
    }

    [Test]
    public async Task GetBudgetPeriodProposal_WithInvalidDate_ReturnsModelValidationError()
    {
        using var request = AuthorizedRequest(
            HttpMethod.Get,
            "/api/budgets/proposal?budgetMonth=not-a-date");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var body = await ReadAsync<Dictionary<string, string[]>>(response);
        Assert.That(body.Data!.Keys, Does.Contain("budgetMonth"));
        Assert.That(BudgetService.RequestedProposalMonth, Is.Null);
    }

    [Test]
    public async Task CreateBudget_ForwardsEveryRequestValueAndReturnsCreatedBudget()
    {
        var input = new CreateBudgetRequest(
            40_250.75m,
            27,
            new DateTime(2026, 8, 1),
            new DateTime(2026, 9, 1),
            true);
        using var request = AuthorizedRequest(HttpMethod.Post, "/api/budgets", input);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(BudgetService.CreateBudgetRequest, Is.EqualTo(input));
        var budget = (await ReadAsync<IReadOnlyList<Budget>>(response)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(budget.Amount, Is.EqualTo(40_250.75m));
            Assert.That(budget.PayDay, Is.EqualTo(27));
            Assert.That(budget.FromMonth, Is.EqualTo(new DateTime(2026, 8, 1)));
            Assert.That(budget.ToMonth, Is.EqualTo(new DateTime(2026, 9, 1)));
            Assert.That(budget.IsCommitted, Is.True);
            Assert.That(budget.AvailableAmount, Is.EqualTo(40_250.75m));
        });
    }

    [Test]
    public async Task CreateBudget_WhenServiceRejectsPeriod_ReturnsBadRequest()
    {
        BudgetService.Fail(
            nameof(RecordingBudgetService.CreateBudgetAsync),
            "A budget already exists for this period.");
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/budgets",
            new CreateBudgetRequest(
                30_000m,
                25,
                new DateTime(2026, 7, 1),
                new DateTime(2026, 7, 1),
                true));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("A budget already exists for this period."));
    }

    [Test]
    public async Task UpdateBudget_BindsRouteIdAndAllReplacementValues()
    {
        var input = new UpdateBudgetRequest(
            36_800m,
            26,
            new DateTime(2026, 7, 1),
            new DateTime(2026, 8, 1));
        using var request = AuthorizedRequest(HttpMethod.Put, "/api/budgets/87", input);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(BudgetService.UpdateBudgetCall, Is.EqualTo((87, input)));
        var budget = (await ReadAsync<IReadOnlyList<Budget>>(response)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(budget.Id, Is.EqualTo(87));
            Assert.That(budget.Amount, Is.EqualTo(36_800m));
            Assert.That(budget.AvailableAmount, Is.EqualTo(24_800m));
        });
    }

    [Test]
    public async Task FinalizeBudget_ReturnsFinalizedStateAndForwardsIdentifier()
    {
        using var request = AuthorizedRequest(HttpMethod.Post, "/api/budgets/41/finalize");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(BudgetService.FinalizedBudgetId, Is.EqualTo(41));
        var body = await ReadAsync<Budget>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Message, Is.EqualTo("Budget finalized successfully."));
            Assert.That(body.Data!.Id, Is.EqualTo(41));
            Assert.That(body.Data.IsFinalized, Is.True);
            Assert.That(body.Data.Amount, Is.EqualTo(32_500m));
        });
    }

    [TestCase("GET")]
    [TestCase("POST")]
    public async Task GetRuleOptions_SupportsBothVerbsAndReturnsGroupedProviderData(string method)
    {
        using var request = AuthorizedRequest(
            new HttpMethod(method),
            "/api/budgets/rule-options");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var option = (await ReadAsync<IReadOnlyList<BudgetRuleOptions>>(response)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(option.Provider, Is.EqualTo("capitec"));
            Assert.That(option.Categories, Is.EqualTo(new[] { "Groceries", "Transport" }));
            Assert.That(option.Descriptions, Is.EqualTo(new[] { "CHECKERS", "ENGEN" }));
            Assert.That(option.DescriptionsByCategory.Single().Category, Is.EqualTo("Groceries"));
            Assert.That(option.DescriptionsByCategory.Single().Descriptions, Is.EqualTo(new[] { "CHECKERS" }));
        });
    }

    [Test]
    public async Task CreateBudgetItem_ForwardsRulesComponentsAndDatesAndReturnsCalculatedValues()
    {
        var input = CreateItemRequest();
        using var request = AuthorizedRequest(HttpMethod.Post, "/api/budgets/items", input);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var forwarded = BudgetService.CreateBudgetItemRequest!;
        Assert.Multiple(() =>
        {
            Assert.That(forwarded.Name, Is.EqualTo(input.Name));
            Assert.That(forwarded.Amount, Is.EqualTo(input.Amount));
            Assert.That(forwarded.BudgetId, Is.EqualTo(input.BudgetId));
            Assert.That(forwarded.BudgetMonth, Is.EqualTo(input.BudgetMonth));
            Assert.That(forwarded.FromDate, Is.EqualTo(input.FromDate));
            Assert.That(forwarded.ToDate, Is.EqualTo(input.ToDate));
            Assert.That(forwarded.IsRecurring, Is.EqualTo(input.IsRecurring));
            Assert.That(forwarded.IsMinimumAmount, Is.EqualTo(input.IsMinimumAmount));
            Assert.That(forwarded.TransactionCategoryId, Is.EqualTo(input.TransactionCategoryId));
            Assert.That(forwarded.Rules, Is.EqualTo(input.Rules));
            Assert.That(forwarded.ComponentBudgetItemIds, Is.EqualTo(input.ComponentBudgetItemIds));
            Assert.That(forwarded.ExcludedComponentBudgetItemIds, Is.EqualTo(input.ExcludedComponentBudgetItemIds));
            Assert.That(forwarded.Icon, Is.EqualTo(input.Icon));
        });
        var item = (await ReadAsync<BudgetItem>(response)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(item.Id, Is.EqualTo(73));
            Assert.That(item.Name, Is.EqualTo("Fuel"));
            Assert.That(item.Icon, Is.EqualTo("gas-pump"));
            Assert.That(item.Amount, Is.EqualTo(3_250m));
            Assert.That(item.SpentAmount, Is.EqualTo(675.25m));
            Assert.That(item.RemainingAmount, Is.EqualTo(2_574.75m));
            Assert.That(item.Rules.Single().Provider, Is.EqualTo("discovery"));
            Assert.That(item.Rules.Single().DescriptionValue, Is.EqualTo("SHELL"));
        });
    }

    [Test]
    public async Task UpdateBudgetItem_BindsRouteAndReplacementPayload()
    {
        var create = CreateItemRequest();
        var input = new UpdateBudgetItemRequest(
            "Transport",
            4_100m,
            create.BudgetId,
            create.BudgetMonth,
            create.FromDate,
            create.ToDate,
            false,
            true,
            12,
            create.Rules,
            [74, 75],
            [76],
            "car");
        using var request = AuthorizedRequest(HttpMethod.Put, "/api/budgets/items/73", input);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var forwarded = BudgetService.UpdateBudgetItemCall;
        Assert.Multiple(() =>
        {
            Assert.That(forwarded, Is.Not.Null);
            Assert.That(forwarded!.Value.Id, Is.EqualTo(73));
            Assert.That(forwarded.Value.Request.Name, Is.EqualTo(input.Name));
            Assert.That(forwarded.Value.Request.Amount, Is.EqualTo(input.Amount));
            Assert.That(forwarded.Value.Request.BudgetId, Is.EqualTo(input.BudgetId));
            Assert.That(forwarded.Value.Request.BudgetMonth, Is.EqualTo(input.BudgetMonth));
            Assert.That(forwarded.Value.Request.FromDate, Is.EqualTo(input.FromDate));
            Assert.That(forwarded.Value.Request.ToDate, Is.EqualTo(input.ToDate));
            Assert.That(forwarded.Value.Request.IsRecurring, Is.EqualTo(input.IsRecurring));
            Assert.That(forwarded.Value.Request.IsMinimumAmount, Is.EqualTo(input.IsMinimumAmount));
            Assert.That(forwarded.Value.Request.TransactionCategoryId, Is.EqualTo(input.TransactionCategoryId));
            Assert.That(forwarded.Value.Request.Rules, Is.EqualTo(input.Rules));
            Assert.That(forwarded.Value.Request.ComponentBudgetItemIds, Is.EqualTo(input.ComponentBudgetItemIds));
            Assert.That(
                forwarded.Value.Request.ExcludedComponentBudgetItemIds,
                Is.EqualTo(input.ExcludedComponentBudgetItemIds));
            Assert.That(forwarded.Value.Request.Icon, Is.EqualTo(input.Icon));
        });
        var item = (await ReadAsync<BudgetItem>(response)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(item.Id, Is.EqualTo(73));
            Assert.That(item.Name, Is.EqualTo("Transport"));
            Assert.That(item.Amount, Is.EqualTo(4_100m));
            Assert.That(item.Icon, Is.EqualTo("car"));
            Assert.That(item.SpentAmount, Is.EqualTo(925.50m));
            Assert.That(item.RemainingAmount, Is.EqualTo(3_174.50m));
        });
    }

    [Test]
    public async Task DeleteBudget_ForwardsIdentifierAndReturnsSuccess()
    {
        using var request = AuthorizedRequest(HttpMethod.Delete, "/api/budgets/41");
        using var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(BudgetService.DeletedBudgetId, Is.EqualTo(41));
    }

    [Test]
    public async Task DeleteBudget_WhenFinalized_ReturnsBadRequest()
    {
        BudgetService.Fail(nameof(RecordingBudgetService.DeleteBudgetAsync), "A finalized budget can’t be deleted.");
        using var request = AuthorizedRequest(HttpMethod.Delete, "/api/budgets/41");
        using var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(BudgetService.DeletedBudgetId, Is.Null);
    }

    [Test]
    public async Task DeleteBudgetItem_ForwardsIdentifierAndReturnsSuccessContract()
    {
        using var request = AuthorizedRequest(HttpMethod.Delete, "/api/budgets/items/73");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(BudgetService.DeletedBudgetItemId, Is.EqualTo(73));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Budget item deleted successfully."));
    }

    [Test]
    public async Task DeleteBudgetItem_WhenItemIsLocked_ReturnsBadRequest()
    {
        BudgetService.Fail(
            nameof(RecordingBudgetService.DeleteBudgetItemAsync),
            "Finalized budget items cannot be deleted.");
        using var request = AuthorizedRequest(HttpMethod.Delete, "/api/budgets/items/73");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Finalized budget items cannot be deleted."));
    }

    [Test]
    public async Task GetBudgetItemTransactions_ReturnsProviderAccountAndSignedAmounts()
    {
        using var request = AuthorizedRequest(
            HttpMethod.Get,
            "/api/budgets/items/71/transactions");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(BudgetService.TransactionBudgetItemId, Is.EqualTo(71));
        var transactions = (await ReadAsync<IReadOnlyList<BudgetTransaction>>(response)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(transactions.Count, Is.EqualTo(2));
            Assert.That(transactions[0].Provider, Is.EqualTo("capitec"));
            Assert.That(transactions[0].Description, Is.EqualTo("CHECKERS HYPER"));
            Assert.That(transactions[0].Amount, Is.EqualTo(-845.60m));
            Assert.That(transactions[0].AccountNumber, Is.EqualTo("1002345678"));
            Assert.That(transactions[1].Provider, Is.EqualTo("discovery"));
            Assert.That(transactions[1].Amount, Is.EqualTo(-1_280.15m));
        });
    }

    [TestCase("", false)]
    [TestCase("?includeLedgerTransaction=false", false)]
    [TestCase("?includeLedgerTransaction=true", true)]
    public async Task GetBudgetItemTransactions_PassesLedgerOptInToService(string query, bool expected)
    {
        using var request = AuthorizedRequest(
            HttpMethod.Get,
            "/api/budgets/items/71/transactions" + query);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(BudgetService.TransactionBudgetItemId, Is.EqualTo(71));
        Assert.That(BudgetService.RequestedLedgerTransaction, Is.EqualTo(expected));
    }

    [Test]
    public async Task GetBudgetItemTransactions_WhenItemDoesNotExist_ReturnsBadRequest()
    {
        BudgetService.Fail(
            nameof(RecordingBudgetService.GetBudgetItemTransactionsAsync),
            "Budget item 999 was not found.");
        using var request = AuthorizedRequest(
            HttpMethod.Get,
            "/api/budgets/items/999/transactions");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Budget item 999 was not found."));
    }

    private static CreateBudgetItemRequest CreateItemRequest() =>
        new(
            "Fuel",
            3_250m,
            41,
            new DateTime(2026, 7, 1),
            new DateTime(2026, 6, 25),
            new DateTime(2026, 7, 24),
            true,
            false,
            12,
            [new CreateBudgetRuleRequest(
                "discovery",
                "Transport",
                "SHELL",
                DescriptionMatchType.Contains,
                "Fuel stations")],
            [74, 75],
            [76],
            "gas-pump");
}
