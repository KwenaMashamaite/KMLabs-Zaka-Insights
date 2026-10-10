using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Budgets;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class FinancialToolProviderTests
{
    [Test]
    public void LoanTools_Registered_DescribeCompleteLoanAndCreditCardData()
    {
        var provider = new LoanToolProvider(
            Substitute.For<ILoanService>(),
            NullLogger<LoanToolProvider>.Instance);

        var tools = provider.GetTools();

        Assert.Multiple(() =>
        {
            Assert.That(tools, Has.Count.EqualTo(2));
            Assert.That(tools.Any(tool => tool.Description.Contains("debt overview", StringComparison.OrdinalIgnoreCase)), Is.True);
            Assert.That(tools.Any(tool => tool.Description.Contains("credit limit", StringComparison.OrdinalIgnoreCase)), Is.True);
            Assert.That(tools.Any(tool => tool.Description.Contains("available credit", StringComparison.OrdinalIgnoreCase)), Is.True);
            Assert.That(tools.Any(tool => tool.Description.Contains("utilization", StringComparison.OrdinalIgnoreCase)), Is.True);
        });
    }

    [Test]
    public void FinancialDataTools_Registered_ExposeReadOperations()
    {
        Assert.That(
            new FinancialDataToolProvider(Substitute.For<IFinancialDataService>()).GetTools(),
            Has.Count.EqualTo(7));
    }

    [Test]
    public void CategorizationTools_Registered_ExposeReadOperations()
    {
        Assert.That(
            new CategorizationToolProvider(
                Substitute.For<ITransactionCategorizationService>(),
                Substitute.For<ICustomTransactionCategoryService>()).GetTools(),
            Has.Count.EqualTo(4));
    }

    [Test]
    public void BudgetTools_Registered_ExposeReadOperations()
    {
        Assert.That(new BudgetToolProvider(Substitute.For<IBudgetService>()).GetTools(), Has.Count.EqualTo(6));
    }

    [TestCase("Takeaway")]
    [TestCase("Takeaways")]
    [TestCase("takeout spending")]
    public async Task BudgetItems_SearchText_ReturnsCompoundNameMatch(string searchText)
    {
        var service = Substitute.For<IBudgetService>();
        IReadOnlyList<BudgetItem> items =
        [
            CreateBudgetItem(17, "Restaurants & Takeaways", "Restaurants & Takeaways"),
            CreateBudgetItem(18, "Fuel", "Fuel")
        ];
        service
            .GetBudgetItemsAsync(
                Arg.Any<DateTime?>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(items);
        var tool = new BudgetToolProvider(service)
            .GetTools()
            .Single(candidate => candidate.Name.Contains("GetBudgetItems", StringComparison.Ordinal));

        var result = await tool.InvokeAsync(new AIFunctionArguments
        {
            ["searchText"] = searchText
        });
        var matches = JsonSerializer.Deserialize<IReadOnlyList<BudgetItem>>(GetSerializedResult(result));

        Assert.Multiple(() =>
        {
            Assert.That(matches, Has.Count.EqualTo(1));
            Assert.That(matches![0].Name, Is.EqualTo("Restaurants & Takeaways"));
        });
        await service.Received(1).GetBudgetItemsAsync(
            null,
            null,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task BudgetItemSpendSummaries_SearchText_ReturnsMatchesAcrossMonths()
    {
        var service = Substitute.For<IBudgetService>();
        IReadOnlyList<BudgetItemSpendSummary> summaries =
        [
            new(11, 1, new DateTime(2026, 7, 1), "Restaurants & Takeaways", 1_500m, 1_250m, false, "Restaurants & Takeaways"),
            new(21, 2, new DateTime(2026, 8, 1), "Restaurants & Takeaways", 1_500m, 1_620m, false, "Restaurants & Takeaways"),
            new(31, 3, new DateTime(2026, 9, 1), "Restaurants & Takeaways", 1_500m, 2_525.20m, false, "Restaurants & Takeaways"),
            new(32, 3, new DateTime(2026, 9, 1), "Fuel", 3_500m, 645.28m, false, "Fuel")
        ];
        service
            .GetBudgetItemSpendSummariesAsync(
                Arg.Any<DateTime>(),
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>())
            .Returns(summaries);
        var tool = new BudgetToolProvider(service)
            .GetTools()
            .Single(candidate => candidate.Name.Contains("GetBudgetItemSpendSummaries", StringComparison.Ordinal));

        var result = await tool.InvokeAsync(new AIFunctionArguments
        {
            ["fromBudgetMonth"] = new DateTime(2026, 7, 1),
            ["toBudgetMonth"] = new DateTime(2026, 9, 1),
            ["searchText"] = "takeout"
        });
        var matches = JsonSerializer.Deserialize<IReadOnlyList<BudgetItemSpendSummary>>(GetSerializedResult(result));

        Assert.Multiple(() =>
        {
            Assert.That(matches, Has.Count.EqualTo(3));
            Assert.That(matches, Has.All.Property(nameof(BudgetItemSpendSummary.Name)).EqualTo("Restaurants & Takeaways"));
            Assert.That(matches!.Select(summary => summary.BudgetMonth), Is.EqualTo(new[]
            {
                new DateTime(2026, 7, 1),
                new DateTime(2026, 8, 1),
                new DateTime(2026, 9, 1)
            }));
        });
    }

    [Test]
    public void SavingsTools_Registered_ExposeReadOperations()
    {
        Assert.That(new SavingsToolProvider(Substitute.For<ISavingsService>()).GetTools(), Has.Count.EqualTo(6));
    }

    [Test]
    public void SalaryTools_Registered_ExposeReadOperations()
    {
        Assert.That(new SalaryToolProvider(Substitute.For<ISalaryService>()).GetTools(), Has.Count.EqualTo(2));
    }

    [Test]
    public void BenefitsTools_Registered_ExposeReadOperations()
    {
        Assert.That(new BenefitsToolProvider(Substitute.For<IBenefitsService>()).GetTools(), Has.Count.EqualTo(1));
    }

    [Test]
    public void ReportTools_Registered_ExposeReadOperations()
    {
        Assert.That(new ReportsToolProvider(Substitute.For<IReportsService>()).GetTools(), Has.Count.EqualTo(1));
    }

    private static BudgetItem CreateBudgetItem(
        int id,
        string name,
        string transactionCategoryName)
    {
        return new BudgetItem(
            id,
            name,
            "wallet",
            1_500m,
            false,
            true,
            false,
            false,
            null,
            null,
            null,
            null,
            9,
            new DateTime(2026, 9, 1),
            33_690.46m,
            18_000m,
            15_690.46m,
            new DateTime(2026, 8, 25),
            new DateTime(2026, 9, 24),
            1_250m,
            250m,
            4,
            new DateTime(2026, 8, 20, 12, 0, 0, DateTimeKind.Utc),
            7,
            transactionCategoryName,
            [],
            []);
    }

    private static string GetSerializedResult(object? result)
    {
        return result switch
        {
            string value => value,
            JsonElement { ValueKind: JsonValueKind.String } element => element.GetString()!,
            JsonElement element => element.GetRawText(),
            _ => throw new AssertionException($"Expected a serialized tool result but received {result?.GetType().Name ?? "null"}.")
        };
    }
}
