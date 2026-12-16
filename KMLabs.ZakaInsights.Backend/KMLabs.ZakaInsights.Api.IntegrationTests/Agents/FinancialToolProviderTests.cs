using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.DataAccess.Budgets.Context;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Context;
using KMLabs.ZakaInsights.DataAccess.Savings.Context;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Transfers.Context;
using Microsoft.EntityFrameworkCore;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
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
            Assert.That(tools.Any(tool => tool.Function.Description.Contains("debt overview", StringComparison.OrdinalIgnoreCase)), Is.True);
            Assert.That(tools.Any(tool => tool.Function.Description.Contains("credit limit", StringComparison.OrdinalIgnoreCase)), Is.True);
            Assert.That(tools.Any(tool => tool.Function.Description.Contains("available credit", StringComparison.OrdinalIgnoreCase)), Is.True);
            Assert.That(tools.Any(tool => tool.Function.Description.Contains("utilization", StringComparison.OrdinalIgnoreCase)), Is.True);
        });
    }

    [Test]
    public void FinancialTools_Registered_SeparateResponsibilitiesWithoutChangingInventory()
    {
        var service = Substitute.For<IFinancialDataService>();
        var encryptor = new PlaintextTestDataEncryptor();
        using var capitec = new CapitecBankDbContext(new DbContextOptionsBuilder<CapitecBankDbContext>().Options, encryptor);
        using var discovery = new DiscoveryBankDbContext(new DbContextOptionsBuilder<DiscoveryBankDbContext>().Options, encryptor);
        using var transfers = new TransfersDbContext(new DbContextOptionsBuilder<TransfersDbContext>().Options, new PlaintextTestDataEncryptor());
        var transactions = new TransactionsToolProvider(service, capitec, discovery);
        var rules = new TransactionRulesToolProvider(service, capitec, discovery, transfers);
        var accounts = new AccountsToolProvider(service, capitec, discovery);
        var tools = transactions.GetTools().Concat(rules.GetTools()).Concat(accounts.GetTools()).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(transactions.GetTools().Count, Is.EqualTo(8));
            Assert.That(rules.GetTools().Count, Is.EqualTo(11));
            Assert.That(accounts.GetTools().Count, Is.EqualTo(4));
            Assert.That(tools.Count(tool => tool.Kind == AgentPermissionKind.Read), Is.EqualTo(7));
            Assert.That(tools.Count(tool => tool.Kind == AgentPermissionKind.Write), Is.EqualTo(16));
            Assert.That(tools.Select(tool => tool.Function.Name), Is.Unique);
        });
    }

    [Test]
    public void BankTools_AllProvidersRegistered_UseUniqueProviderQualifiedNames()
    {
        var capitec = new CapitecBankToolProvider(Substitute.For<ICapitecBankService>(), NullLogger<CapitecBankToolProvider>.Instance);
        var discovery = new DiscoveryBankToolProvider(Substitute.For<IDiscoveryBankService>(), NullLogger<DiscoveryBankToolProvider>.Instance);
        var tools = capitec.GetTools().Concat(new CapitecBankAccountsToolProvider(capitec).GetTools())
            .Concat(discovery.GetTools()).Concat(new DiscoveryBankAccountsToolProvider(discovery).GetTools()).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(tools.Select(tool => tool.Function.Name), Is.Unique);
            Assert.That(tools.Select(tool => tool.Function.Name), Is.EquivalentTo(new[]
            {
                "GetCapitecAccounts",
                "GetCapitecTransactions",
                "GetCapitecTransactionSummaries",
                "GetDiscoveryAccounts",
                "GetDiscoveryTransactions",
                "GetDiscoveryTransactionSummaries"
            }));
        });
    }

    [Test]
    public void CategorizationTools_Registered_ExposeReadOperations()
    {
        using var database = new CategorizationDbContext(new DbContextOptionsBuilder<CategorizationDbContext>().Options);
        var tools = new CategorizationToolProvider(Substitute.For<ITransactionCategorizationService>(),
            Substitute.For<ICustomTransactionCategoryService>(), Substitute.For<IFinancialDataService>(),
            Substitute.For<ICurrentUserContext>(), database).GetTools();
        Assert.Multiple(() =>
        {
            Assert.That(tools.Count(tool => tool.Kind == AgentPermissionKind.Read), Is.EqualTo(4));
            Assert.That(tools.Count(tool => tool.Kind == AgentPermissionKind.Write), Is.EqualTo(3));
        });
    }

    [Test]
    public void BudgetTools_Registered_ExposeReadOperations()
    {
        using var database = CreateBudgetContext();
        var tools = CreateBudgetProvider(Substitute.For<IBudgetService>(), database).GetTools();
        Assert.Multiple(() =>
        {
            Assert.That(tools.Count(tool => tool.Kind == AgentPermissionKind.Read), Is.EqualTo(6));
            Assert.That(tools.Count(tool => tool.Kind == AgentPermissionKind.Write), Is.EqualTo(5));
        });
    }

    [Test]
    public async Task BudgetItems_Month_ReturnsEveryAvailableItemWithDetails()
    {
        var service = Substitute.For<IBudgetService>();
        IReadOnlyList<BudgetItem> items =
        [
            CreateBudgetItem(17, "Transportation", "Transport"),
            CreateBudgetItem(18, "Fuel", "Fuel")
        ];
        service
            .GetBudgetItemsAsync(
                Arg.Any<DateTime?>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(items);
        using var database = CreateBudgetContext();
        var tool = CreateBudgetProvider(service, database)
            .GetTools()
            .Select(tool => tool.Function).Single(candidate => candidate.Name.Contains("GetBudgetItems", StringComparison.Ordinal));
        var budgetMonth = new DateTime(2026, 9, 1);

        var result = await tool.InvokeAsync(new AIFunctionArguments
        {
            ["budgetMonth"] = budgetMonth
        });
        var returnedItems = JsonSerializer.Deserialize<IReadOnlyList<BudgetItem>>(GetSerializedResult(result))
            ?? throw new AssertionException("The budget-items tool returned null.");

        Assert.Multiple(() =>
        {
            Assert.That(returnedItems, Has.Count.EqualTo(2));
            Assert.That(returnedItems.Select(item => item.Name), Is.EqualTo(new[]
            {
                "Transportation",
                "Fuel"
            }));
            Assert.That(returnedItems[0].TransactionCategoryName, Is.EqualTo("Transport"));
            Assert.That(returnedItems[0].Amount, Is.EqualTo(1_500m));
            Assert.That(returnedItems[0].SpentAmount, Is.EqualTo(1_250m));
        });
        await service.Received(1).GetBudgetItemsAsync(
            budgetMonth,
            null,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task BudgetItemSpendSummaries_Range_ReturnsEveryItemAcrossRequestedMonths()
    {
        var service = Substitute.For<IBudgetService>();
        var firstMonth = new DateTime(2026, 5, 1);
        var finalMonth = new DateTime(2026, 9, 1);
        IReadOnlyList<BudgetItemSpendSummary> summaries = Enumerable
            .Range(0, 5)
            .SelectMany(monthOffset => new[]
            {
                new BudgetItemSpendSummary(
                    100 + monthOffset,
                    10 + monthOffset,
                    firstMonth.AddMonths(monthOffset),
                    "Transportation",
                    3_500m,
                    1_250m + monthOffset,
                    false,
                    "Transport"),
                new BudgetItemSpendSummary(
                    200 + monthOffset,
                    10 + monthOffset,
                    firstMonth.AddMonths(monthOffset),
                    "Groceries",
                    4_000m,
                    2_000m + monthOffset,
                    false,
                    "Groceries")
            })
            .ToList();
        service
            .GetBudgetItemSpendSummariesAsync(
                Arg.Any<DateTime>(),
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>())
            .Returns(summaries);
        using var database = CreateBudgetContext();
        var tool = CreateBudgetProvider(service, database)
            .GetTools()
            .Select(tool => tool.Function).Single(candidate => candidate.Name.Contains("GetBudgetItemSpendSummaries", StringComparison.Ordinal));

        var result = await tool.InvokeAsync(new AIFunctionArguments
        {
            ["fromBudgetMonth"] = firstMonth,
            ["toBudgetMonth"] = finalMonth
        });
        var returnedSummaries = JsonSerializer.Deserialize<IReadOnlyList<BudgetItemSpendSummary>>(GetSerializedResult(result))
            ?? throw new AssertionException("The budget-item summaries tool returned null.");

        Assert.Multiple(() =>
        {
            Assert.That(returnedSummaries, Has.Count.EqualTo(10));
            Assert.That(returnedSummaries.Select(summary => summary.Name).Distinct(), Is.EquivalentTo(new[]
            {
                "Transportation",
                "Groceries"
            }));
            Assert.That(
                returnedSummaries.Select(summary => summary.BudgetMonth).Distinct(),
                Is.EqualTo(Enumerable.Range(0, 5).Select(firstMonth.AddMonths)));
        });
        await service.Received(1).GetBudgetItemSpendSummariesAsync(
            firstMonth,
            finalMonth,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public void SavingsTools_Registered_ExposeReadOperations()
    {
        using var database = new SavingsDbContext(new DbContextOptionsBuilder<SavingsDbContext>().Options, new PlaintextTestDataEncryptor());
        var tools = new SavingsToolProvider(Substitute.For<ISavingsService>(), database).GetTools();
        Assert.Multiple(() =>
        {
            Assert.That(tools.Count(tool => tool.Kind == AgentPermissionKind.Read), Is.EqualTo(6));
            Assert.That(tools.Count(tool => tool.Kind == AgentPermissionKind.Write), Is.EqualTo(6));
        });
    }

    [Test]
    public void SalaryTools_Registered_ExposeReadOperations()
    {
        Assert.That(new SalaryToolProvider(Substitute.For<ISalaryService>()).GetTools(), Has.Count.EqualTo(2));
    }

    [Test]
    public void BenefitsTools_Registered_ExposeReadOperations()
    {
        using var database = new StandardBankPetrolCardDbContext(new DbContextOptionsBuilder<StandardBankPetrolCardDbContext>().Options,
            new PlaintextTestDataEncryptor());
        var tools = new BenefitsToolProvider(Substitute.For<IBenefitsService>(), database).GetTools();
        Assert.Multiple(() =>
        {
            Assert.That(tools.Count(tool => tool.Kind == AgentPermissionKind.Read), Is.EqualTo(1));
            Assert.That(tools.Count(tool => tool.Kind == AgentPermissionKind.Write), Is.EqualTo(1));
        });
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
    private static BudgetsDbContext CreateBudgetContext()
    {
        return new BudgetsDbContext(new DbContextOptionsBuilder<BudgetsDbContext>().Options, new PlaintextTestDataEncryptor());
    }

    private static BudgetToolProvider CreateBudgetProvider(IBudgetService service, BudgetsDbContext database)
    {
        return new BudgetToolProvider(service, Substitute.For<IBudgetWriteSnapshotReader>(), database);
    }
}
