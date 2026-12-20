using System.Net;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Rules;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

[TestFixture]
[NonParallelizable]
internal sealed class FinancialDataControllerIntegrationTests : AuthenticatedIntegrationTestBase
{
    private static readonly ZInAccount Account = new(
        "capitec",
        "ACC-001",
        "Credit Card",
        ZInAccountKind.Credit,
        "Everyday credit",
        -4_250m,
        -2_000m,
        15_750m,
        new DateTime(2026, 7, 1),
        new DateTime(2026, 7, 31),
        20_000m,
        500m,
        4_250m,
        new DateTime(2026, 8, 20),
        null,
        18.5m,
        [new DateTime(2026, 6, 1), new DateTime(2026, 7, 1)],
        [
            new ZInStatementHistory(new DateTime(2026, 6, 1), DateTime.UtcNow, 81),
            new ZInStatementHistory(new DateTime(2026, 7, 1), DateTime.UtcNow, 82),
            new ZInStatementHistory(new DateTime(2026, 7, 1), DateTime.UtcNow, 82)
        ]);

    private static readonly ZInTransaction Transaction = new(
        "capitec",
        501,
        "ACC-001",
        new DateTime(2026, 7, 15),
        "CHECKERS HYPER",
        "CHECKERS HYPER",
        null,
        "Groceries",
        "Groceries",
        null,
        null,
        845.60m,
        5m,
        -4_250m,
        "CARD-123",
        "Statement");

    private static readonly ZInCreditUtilization Utilization = new(
        20_000m,
        30m,
        [
            new ZInCreditUtilizationPoint(
                new DateTime(2026, 7, 15),
                4_250m,
                20_000m,
                6_000m)
        ]);

    private static readonly ZInTransactionQueryResult QueryResult = new([Transaction], []);

    [SetUp]
    public void ConfigureFinancialData()
    {
        Factory.FinancialDataService.GetAccountsAsync(Arg.Any<CancellationToken>())
            .Returns([Account]);
        Factory.FinancialDataService.GetAccountsAsync(
                Arg.Any<string>(),
                Arg.Any<CancellationToken>())
            .Returns([Account]);
        Factory.FinancialDataService.UpdateAccountAsync(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<UpdateZInAccountRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(call => Account with { Name = call.Arg<UpdateZInAccountRequest>().Name });
        Factory.FinancialDataService.DeleteAccountAsync(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        Factory.FinancialDataService.DeleteStatementAsync(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        Factory.DocumentService
            .DeleteAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        Factory.FinancialDataService.GetCreditUtilizationAsync(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>())
            .Returns(Utilization);
        Factory.FinancialDataService.GetCombinedCreditUtilizationAsync(
                Arg.Any<ZInCombinedCreditUtilizationRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(Utilization with { CreditLimit = 50_000m });
        Factory.FinancialDataService.SetCreditUtilizationTargetAsync(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<UpdateZInUtilizationTargetRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(call => Utilization with { TargetPercent = call.Arg<UpdateZInUtilizationTargetRequest>().TargetPercent });
        Factory.FinancialDataService.QueryTransactionsAsync(
                Arg.Any<string>(),
                Arg.Any<ZInTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns(QueryResult);
        Factory.FinancialDataService.QueryTransactionsAsync(
                Arg.Any<ZInMultiProviderTransactionQueryRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(QueryResult);
        Factory.FinancialDataService.GetSystemTransferRulesAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new ZInSystemTransferRule(
                    "discovery-credit-card-overdue-payment",
                    "Credit-card overdue payment",
                    "Discovery",
                    KMLabs.ZakaInsights.Domain.Financial.TransferRuleType.InterAccount,
                    "Money out: Transfer from available balance to account …",
                    "Money in: Payment of overdue amount",
                    "Same date and amount.",
                    true)
            ]);
        Factory.FinancialDataService.SaveTransactionSplitAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<SaveZInTransactionSplitRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(
            [
                Transaction with { Id = 601, ParentTransactionId = 501, Description = "Groceries" },
                Transaction with { Id = 602, ParentTransactionId = 501, Description = "Household" }
            ]);
        Factory.FinancialDataService.UpdateSplitTransactionAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<UpdateZInSplitTransactionRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(Transaction with { Id = 601, ParentTransactionId = 501, Description = "Updated child" });
        Factory.FinancialDataService.RevertTransactionSplitAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(Transaction with { IsSplitParent = false });
        Factory.FinancialDataService.GetTransactionOverrideHistoryAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(
            [
                new ZInTransactionOverrideHistoryEntry(
                    1,
                    "Category",
                    null,
                    "Food",
                    new DateTime(2026, 7, 20, 10, 0, 0, DateTimeKind.Utc))
            ]);
        Factory.FinancialDataService.GetTransactionOverrideRulesAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new ZInTransactionOverrideRule(
                    "capitec",
                    14,
                    "CHECKERS HYPER",
                    "Groceries",
                    "Food",
                    new DateTime(2026, 7, 20, 10, 0, 0, DateTimeKind.Utc))
            ]);
        Factory.FinancialDataService.DeleteTransactionOverrideRuleAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        Factory.FinancialDataService.UpdateTransactionDescriptionOverrideAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<UpdateZInTransactionDescriptionOverrideRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(call => Transaction with
            {
                Description = call.Arg<UpdateZInTransactionDescriptionOverrideRequest>().Description,
                DescriptionOverride = call.Arg<UpdateZInTransactionDescriptionOverrideRequest>().Description
            });
        Factory.FinancialDataService.ClearTransactionDescriptionOverrideAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(Transaction);
        Factory.FinancialDataService.GetCustomTransactionCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new CustomTransactionCategory(
                    31,
                    "Food",
                    DateTime.UtcNow,
                    DateTime.UtcNow)
            ]);
        Factory.FinancialDataService.CreateCustomTransactionCategoryAsync(
                Arg.Any<SaveCustomTransactionCategoryRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(call => new CustomTransactionCategory(
                32,
                call.Arg<SaveCustomTransactionCategoryRequest>().Name,
                DateTime.UtcNow,
                DateTime.UtcNow));
        Factory.FinancialDataService.UpdateTransactionCategoryOverrideAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<UpdateZInTransactionCategoryOverrideRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(call => Transaction with
            {
                Category = call.Arg<UpdateZInTransactionCategoryOverrideRequest>().Category,
                CategoryOverride = call.Arg<UpdateZInTransactionCategoryOverrideRequest>().Category
            });
        Factory.FinancialDataService.ClearTransactionCategoryOverrideAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(Transaction);
    }

    [TestCase("GET", "/api/financial-data/accounts")]
    [TestCase("GET", "/api/financial-data/providers/capitec/accounts")]
    [TestCase("PUT", "/api/financial-data/providers/capitec/accounts/ACC-001")]
    [TestCase("DELETE", "/api/financial-data/providers/capitec/accounts/ACC-001")]
    [TestCase("DELETE", "/api/financial-data/providers/capitec/accounts/ACC-001/statements/2026/7")]
    [TestCase("GET", "/api/financial-data/providers/capitec/accounts/ACC-001/credit-utilization")]
    [TestCase("POST", "/api/financial-data/credit-utilization/combined")]
    [TestCase("PUT", "/api/financial-data/providers/capitec/accounts/ACC-001/credit-utilization-target")]
    [TestCase("POST", "/api/financial-data/providers/capitec/transactions/query")]
    [TestCase("POST", "/api/financial-data/transactions/query")]
    [TestCase("PUT", "/api/financial-data/providers/capitec/transactions/501/split")]
    [TestCase("PUT", "/api/financial-data/providers/capitec/transactions/601/split-child")]
    [TestCase("DELETE", "/api/financial-data/providers/capitec/transactions/501/split")]
    [TestCase("GET", "/api/financial-data/providers/capitec/transactions/501/override-history")]
    [TestCase("GET", "/api/financial-data/transaction-override-rules")]
    [TestCase("GET", "/api/financial-data/system-transfer-rules")]
    [TestCase("DELETE", "/api/financial-data/providers/capitec/transaction-override-rules/14")]
    [TestCase("PUT", "/api/financial-data/providers/capitec/transactions/501/description-override")]
    [TestCase("DELETE", "/api/financial-data/providers/capitec/transactions/501/description-override")]
    [TestCase("POST", "/api/financial-data/providers/capitec/transaction-categories")]
    [TestCase("PUT", "/api/financial-data/providers/capitec/transactions/501/category-override")]
    [TestCase("DELETE", "/api/financial-data/providers/capitec/transactions/501/category-override")]
    public async Task Endpoint_WithoutAccessToken_ReturnsUnauthorized(string method, string path)
    {
        var response = await Client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task AccountQueriesAndUpdate_ReturnCompleteDataAndForwardRoutes()
    {
        using var allRequest = AuthorizedRequest(HttpMethod.Get, "/api/financial-data/accounts");
        var allResponse = await Client.SendAsync(allRequest);
        var account = (await ReadAsync<IReadOnlyList<ZInAccount>>(allResponse)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(account.AccountNumber, Is.EqualTo("ACC-001"));
            Assert.That(account.Kind, Is.EqualTo(ZInAccountKind.Credit));
            Assert.That(account.CurrentBalance, Is.EqualTo(-4_250m));
            Assert.That(account.CreditLimit, Is.EqualTo(20_000m));
            Assert.That(account.StatementHistory.Count, Is.EqualTo(3));
        });

        using var providerRequest = AuthorizedRequest(
            HttpMethod.Get,
            "/api/financial-data/providers/capitec/accounts");
        var providerResponse = await Client.SendAsync(providerRequest);
        Assert.That(
            (await ReadAsync<IReadOnlyList<ZInAccount>>(providerResponse)).Data!.Single().Provider,
            Is.EqualTo("capitec"));
        await Factory.FinancialDataService.Received(1).GetAccountsAsync(
            "capitec",
            Arg.Any<CancellationToken>());

        var update = new UpdateZInAccountRequest("Household credit");
        using var updateRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/financial-data/providers/capitec/accounts/ACC-001",
            update);
        var updateResponse = await Client.SendAsync(updateRequest);
        Assert.That((await ReadAsync<ZInAccount>(updateResponse)).Data!.Name, Is.EqualTo("Household credit"));
        await Factory.FinancialDataService.Received(1).UpdateAccountAsync(
            "capitec",
            "ACC-001",
            update,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task DeleteAccount_DeletesDistinctAssociatedDocumentsAfterFinancialData()
    {
        using var request = AuthorizedRequest(
            HttpMethod.Delete,
            "/api/financial-data/providers/capitec/accounts/ACC-001");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await Factory.FinancialDataService.Received(1).DeleteAccountAsync(
            "capitec",
            "ACC-001",
            Arg.Any<CancellationToken>());
        await Factory.DocumentService.Received(1).DeleteAsync(
            Arg.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 81, 82 })),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task DeleteStatement_UsesRequestedMonthAndOnlyItsDistinctDocuments()
    {
        using var request = AuthorizedRequest(
            HttpMethod.Delete,
            "/api/financial-data/providers/capitec/accounts/ACC-001/statements/2026/7");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await Factory.FinancialDataService.Received(1).DeleteStatementAsync(
            "capitec",
            "ACC-001",
            new DateTime(2026, 7, 1),
            Arg.Any<CancellationToken>());
        await Factory.DocumentService.Received(1).DeleteAsync(
            Arg.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 82 })),
            Arg.Any<CancellationToken>());
    }

    [TestCase(0)]
    [TestCase(13)]
    public async Task DeleteStatement_WithInvalidMonth_ReturnsBadRequestWithoutSideEffects(int month)
    {
        using var request = AuthorizedRequest(
            HttpMethod.Delete,
            $"/api/financial-data/providers/capitec/accounts/ACC-001/statements/2026/{month}");

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await ReadAsync<object>(response)).Message, Is.EqualTo("Statement month is invalid."));
        await Factory.FinancialDataService.DidNotReceiveWithAnyArgs()
            .DeleteStatementAsync(default!, default!, default, default);
        await Factory.DocumentService.DidNotReceiveWithAnyArgs().DeleteAsync(default!, default);
    }

    [Test]
    public async Task CreditUtilizationEndpoints_ForwardAccountsTargetsAndReturnCalculatedPoints()
    {
        using var accountRequest = AuthorizedRequest(
            HttpMethod.Get,
            "/api/financial-data/providers/capitec/accounts/ACC-001/credit-utilization");
        var accountResponse = await Client.SendAsync(accountRequest);
        var accountValue = (await ReadAsync<ZInCreditUtilization>(accountResponse)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(accountValue.CreditLimit, Is.EqualTo(20_000m));
            Assert.That(accountValue.TargetPercent, Is.EqualTo(30m));
            Assert.That(accountValue.Points.Single().UtilizedAmount, Is.EqualTo(4_250m));
            Assert.That(accountValue.Points.Single().TargetAmount, Is.EqualTo(6_000m));
        });

        var combined = new ZInCombinedCreditUtilizationRequest(
            [new ZInCreditAccountReference("capitec", "ACC-001"), new ZInCreditAccountReference("discovery", "CARD-2")]);
        using var combinedRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/financial-data/credit-utilization/combined",
            combined);
        var combinedResponse = await Client.SendAsync(combinedRequest);
        Assert.That(
            (await ReadAsync<ZInCreditUtilization>(combinedResponse)).Data!.CreditLimit,
            Is.EqualTo(50_000m));
        await Factory.FinancialDataService.Received(1).GetCombinedCreditUtilizationAsync(
            Arg.Is<ZInCombinedCreditUtilizationRequest>(value =>
                value.Accounts.SequenceEqual(combined.Accounts)),
            Arg.Any<CancellationToken>());

        var target = new UpdateZInUtilizationTargetRequest(25m);
        using var targetRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/financial-data/providers/capitec/accounts/ACC-001/credit-utilization-target",
            target);
        var targetResponse = await Client.SendAsync(targetRequest);
        Assert.That(
            (await ReadAsync<ZInCreditUtilization>(targetResponse)).Data!.TargetPercent,
            Is.EqualTo(25m));
    }

    [Test]
    public async Task TransactionQueries_ForwardEveryFilterAndProvider()
    {
        var filter = new ZInTransactionFilter
        {
            AccountNumbers = ["ACC-001"],
            FromDate = new DateTime(2026, 7, 1),
            ToDate = new DateTime(2026, 7, 31),
            Category = "Groceries",
            MinimumMoneyOut = 500m,
            MaximumMoneyOut = 1_000m,
            Flow = ZInTransactionFlow.MoneyOut
        };
        using var providerRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/financial-data/providers/capitec/transactions/query",
            filter);
        var providerResponse = await Client.SendAsync(providerRequest);
        var transaction = (await ReadAsync<ZInTransactionQueryResult>(providerResponse)).Data!.Transactions.Single();
        Assert.Multiple(() =>
        {
            Assert.That(transaction.Id, Is.EqualTo(501));
            Assert.That(transaction.MoneyOut, Is.EqualTo(845.60m));
            Assert.That(transaction.Fee, Is.EqualTo(5m));
            Assert.That(transaction.Balance, Is.EqualTo(-4_250m));
        });
        await Factory.FinancialDataService.Received(1).QueryTransactionsAsync(
            "capitec",
            Arg.Is<ZInTransactionFilter>(value =>
                value.AccountNumbers!.SequenceEqual(new[] { "ACC-001" }) &&
                value.FromDate == new DateTime(2026, 7, 1) &&
                value.ToDate == new DateTime(2026, 7, 31) &&
                value.Category == "Groceries" &&
                value.MinimumMoneyOut == 500m &&
                value.MaximumMoneyOut == 1_000m &&
                value.Flow == ZInTransactionFlow.MoneyOut),
            Arg.Any<CancellationToken>());

        var multi = new ZInMultiProviderTransactionQueryRequest(
            [new ZInProviderTransactionQuery("capitec", filter)]);
        using var multiRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/financial-data/transactions/query",
            multi);
        var multiResponse = await Client.SendAsync(multiRequest);
        Assert.That(
            (await ReadAsync<ZInTransactionQueryResult>(multiResponse)).Data!.Transactions.Count,
            Is.EqualTo(1));
        await Factory.FinancialDataService.Received(1).QueryTransactionsAsync(
            Arg.Is<ZInMultiProviderTransactionQueryRequest>(value =>
                value.Queries.Count == 1 &&
                value.Queries[0].Provider == "capitec" &&
                value.Queries[0].Filter.Category == "Groceries"),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task TransactionSplitEndpoints_ForwardChildrenAndReturnReconciledRows()
    {
        var split = new SaveZInTransactionSplitRequest(
            [
                new SaveZInTransactionSplitChildRequest("Groceries", 500m, "Food"),
                new SaveZInTransactionSplitChildRequest("Household", 345.60m, "Home")
            ]);
        using var saveRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/financial-data/providers/capitec/transactions/501/split",
            split);
        var saveResponse = await Client.SendAsync(saveRequest);
        var children = (await ReadAsync<IReadOnlyList<ZInTransaction>>(saveResponse)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(children.Count, Is.EqualTo(2));
            Assert.That(children, Has.All.Property(nameof(ZInTransaction.ParentTransactionId)).EqualTo(501));
        });
        await Factory.FinancialDataService.Received(1).SaveTransactionSplitAsync(
            "capitec",
            501,
            Arg.Is<SaveZInTransactionSplitRequest>(value => value.Children.SequenceEqual(split.Children)),
            Arg.Any<CancellationToken>());

        var update = new UpdateZInSplitTransactionRequest("Updated child", 500m, "Food");
        using var updateRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/financial-data/providers/capitec/transactions/601/split-child",
            update);
        var updateResponse = await Client.SendAsync(updateRequest);
        Assert.That(
            (await ReadAsync<ZInTransaction>(updateResponse)).Data!.Description,
            Is.EqualTo("Updated child"));
        await Factory.FinancialDataService.Received(1).UpdateSplitTransactionAsync(
            "capitec",
            601,
            update,
            Arg.Any<CancellationToken>());

        using var revertRequest = AuthorizedRequest(
            HttpMethod.Delete,
            "/api/financial-data/providers/capitec/transactions/501/split");
        var revertResponse = await Client.SendAsync(revertRequest);
        Assert.That((await ReadAsync<ZInTransaction>(revertResponse)).Data!.IsSplitParent, Is.False);
    }

    [Test]
    public async Task OverrideHistoryAndFutureRules_ReturnCompleteAuditDataAndDeleteRule()
    {
        using var historyRequest = AuthorizedRequest(
            HttpMethod.Get,
            "/api/financial-data/providers/capitec/transactions/501/override-history");
        var historyResponse = await Client.SendAsync(historyRequest);
        var history = (await ReadAsync<IReadOnlyList<ZInTransactionOverrideHistoryEntry>>(historyResponse)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(history.Field, Is.EqualTo("Category"));
            Assert.That(history.PreviousValue, Is.Null);
            Assert.That(history.NewValue, Is.EqualTo("Food"));
        });

        using var rulesRequest = AuthorizedRequest(
            HttpMethod.Get,
            "/api/financial-data/transaction-override-rules");
        var rulesResponse = await Client.SendAsync(rulesRequest);
        var rule = (await ReadAsync<IReadOnlyList<ZInTransactionOverrideRule>>(rulesResponse)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(rule.Provider, Is.EqualTo("capitec"));
            Assert.That(rule.Description, Is.EqualTo("CHECKERS HYPER"));
            Assert.That(rule.OverrideCategory, Is.EqualTo("Food"));
        });

        using var deleteRequest = AuthorizedRequest(
            HttpMethod.Delete,
            "/api/financial-data/providers/capitec/transaction-override-rules/14");
        var deleteResponse = await Client.SendAsync(deleteRequest);
        Assert.That(deleteResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await Factory.FinancialDataService.Received(1).DeleteTransactionOverrideRuleAsync(
            "capitec",
            14,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task SystemTransferRules_ReturnPersistedRuleDetailsAndEnabledState()
    {
        using var request = AuthorizedRequest(
            HttpMethod.Get,
            "/api/financial-data/system-transfer-rules");

        var response = await Client.SendAsync(request);
        var rule = (await ReadAsync<IReadOnlyList<ZInSystemTransferRule>>(response)).Data!.Single();

        Assert.Multiple(() =>
        {
            Assert.That(rule.Key, Is.EqualTo("discovery-credit-card-overdue-payment"));
            Assert.That(rule.Provider, Is.EqualTo("Discovery"));
            Assert.That(rule.SourcePattern, Does.Contain("available balance"));
            Assert.That(rule.DestinationPattern, Does.Contain("overdue amount"));
            Assert.That(rule.IsEnabled, Is.True);
        });
        await Factory.FinancialDataService.Received(1)
            .GetSystemTransferRulesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task DescriptionOverrideEndpoints_ForwardBulkFlagAndReturnEffectiveDescription()
    {
        var update = new UpdateZInTransactionDescriptionOverrideRequest("Weekly groceries", true);
        using var updateRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/financial-data/providers/capitec/transactions/501/description-override",
            update);
        var updateResponse = await Client.SendAsync(updateRequest);
        Assert.That(
            (await ReadAsync<ZInTransaction>(updateResponse)).Data!.Description,
            Is.EqualTo("Weekly groceries"));
        await Factory.FinancialDataService.Received(1).UpdateTransactionDescriptionOverrideAsync(
            "capitec",
            501,
            update,
            Arg.Any<CancellationToken>());

        using var clearRequest = AuthorizedRequest(
            HttpMethod.Delete,
            "/api/financial-data/providers/capitec/transactions/501/description-override?applyToMatchingTransactions=true");
        var clearResponse = await Client.SendAsync(clearRequest);
        Assert.That(
            (await ReadAsync<ZInTransaction>(clearResponse)).Data!.DescriptionOverride,
            Is.Null);
        await Factory.FinancialDataService.Received(1).ClearTransactionDescriptionOverrideAsync(
            "capitec",
            501,
            true,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task CreateProviderCategory_ReusesExistingOrCreatesTrimmedSharedCategory()
    {
        using var existingRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/financial-data/providers/capitec/transaction-categories",
            new CreateZInProviderCategoryRequest(" food "));
        var existingResponse = await Client.SendAsync(existingRequest);
        Assert.That((await ReadAsync<string>(existingResponse)).Data, Is.EqualTo("Food"));
        await Factory.FinancialDataService.DidNotReceiveWithAnyArgs()
            .CreateCustomTransactionCategoryAsync(default!, default);

        using var createRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/financial-data/providers/discovery/transaction-categories",
            new CreateZInProviderCategoryRequest(" Travel "));
        var createResponse = await Client.SendAsync(createRequest);
        Assert.That((await ReadAsync<string>(createResponse)).Data, Is.EqualTo("Travel"));
        await Factory.FinancialDataService.Received(1).CreateCustomTransactionCategoryAsync(
            new SaveCustomTransactionCategoryRequest("Travel"),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task CreateProviderCategory_WithBlankName_ReturnsBadRequestWithoutPersistence()
    {
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/financial-data/providers/capitec/transaction-categories",
            new CreateZInProviderCategoryRequest("  "));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await ReadAsync<object>(response)).Message, Is.EqualTo("Category name is required."));
        await Factory.FinancialDataService.DidNotReceiveWithAnyArgs()
            .GetCustomTransactionCategoriesAsync(default);
    }

    [Test]
    public async Task CategoryOverrideEndpoints_ForwardFutureAndBulkFlags()
    {
        var update = new UpdateZInTransactionCategoryOverrideRequest("Food", true, true);
        using var updateRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/financial-data/providers/capitec/transactions/501/category-override",
            update);
        var updateResponse = await Client.SendAsync(updateRequest);
        var updated = (await ReadAsync<ZInTransaction>(updateResponse)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(updated.Category, Is.EqualTo("Food"));
            Assert.That(updated.CategoryOverride, Is.EqualTo("Food"));
        });
        await Factory.FinancialDataService.Received(1).UpdateTransactionCategoryOverrideAsync(
            "capitec",
            501,
            update,
            Arg.Any<CancellationToken>());

        using var clearRequest = AuthorizedRequest(
            HttpMethod.Delete,
            "/api/financial-data/providers/capitec/transactions/501/category-override?applyToMatchingTransactions=true");
        var clearResponse = await Client.SendAsync(clearRequest);
        Assert.That((await ReadAsync<ZInTransaction>(clearResponse)).Data!.CategoryOverride, Is.Null);
        await Factory.FinancialDataService.Received(1).ClearTransactionCategoryOverrideAsync(
            "capitec",
            501,
            true,
            Arg.Any<CancellationToken>());
    }
}

[TestFixture]
[NonParallelizable]
internal sealed class TransactionCategoriesControllerIntegrationTests :
    AuthenticatedIntegrationTestBase
{
    private static readonly CustomTransactionCategory CustomCategory = new(
        31,
        "Food",
        new DateTime(2026, 7, 1, 8, 0, 0, DateTimeKind.Utc),
        new DateTime(2026, 7, 2, 8, 0, 0, DateTimeKind.Utc));

    private static readonly TransactionCategory Category = new(
        21,
        "Groceries",
        "cart-shopping",
        new DateTime(2026, 7, 1, 8, 0, 0, DateTimeKind.Utc),
        null,
        null,
        [new TransactionCategoryRule(41, "capitec", "Groceries", "CHECKERS", DescriptionMatchType.Contains, "Retailers")],
        [new TransactionCategoryComponent(22, "Household", false)],
        [],
        []);

    [SetUp]
    public void ConfigureCategories()
    {
        Factory.FinancialDataService.GetCustomTransactionCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns([CustomCategory]);
        Factory.FinancialDataService.CreateCustomTransactionCategoryAsync(
                Arg.Any<SaveCustomTransactionCategoryRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(call => CustomCategory with { Name = call.Arg<SaveCustomTransactionCategoryRequest>().Name });
        Factory.FinancialDataService.UpdateCustomTransactionCategoryAsync(
                Arg.Any<int>(),
                Arg.Any<SaveCustomTransactionCategoryRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(call => CustomCategory with
            {
                Id = call.ArgAt<int>(0),
                Name = call.Arg<SaveCustomTransactionCategoryRequest>().Name
            });
        Factory.FinancialDataService.DeleteCustomTransactionCategoryAsync(
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        Factory.TransactionCategorizationService.GetCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns([Category]);
        Factory.TransactionCategorizationService.GetEffectiveRulesAsync(
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(Category.Rules);
        Factory.TransactionCategorizationService.QueryTransactionsAsync(
                Arg.Any<int>(),
                Arg.Any<ZInTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns(new ZInTransactionQueryResult(
                [
                    new ZInTransaction(
                        "capitec", 501, "ACC-001", new DateTime(2026, 7, 15),
                        "CHECKERS", "CHECKERS", null, "Groceries", "Groceries", null,
                        null, 845.60m, null, -2_000m, null, "Statement")
                ],
                []));
        Factory.TransactionCategorizationService.GetRuleOptionsAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new TransactionCategoryRuleOptions(
                    "capitec",
                    ["Groceries"],
                    ["CHECKERS"],
                    [new TransactionDescriptionGroup("Groceries", ["CHECKERS"])])
            ]);
        Factory.TransactionCategorizationService.CreateCategoryAsync(
                Arg.Any<SaveTransactionCategoryRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(Category);
        Factory.TransactionCategorizationService.UpdateCategoryAsync(
                Arg.Any<int>(),
                Arg.Any<SaveTransactionCategoryRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(Category);
        Factory.TransactionCategorizationService.DeleteCategoryAsync(
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
    }

    [TestCase("GET", "/api/transaction-categories/bank-icons")]
    [TestCase("PUT", "/api/transaction-categories/bank-icons")]
    [TestCase("GET", "/api/transaction-categories/custom")]
    [TestCase("POST", "/api/transaction-categories/custom")]
    [TestCase("PUT", "/api/transaction-categories/custom/31")]
    [TestCase("DELETE", "/api/transaction-categories/custom/31")]
    [TestCase("GET", "/api/transaction-categories")]
    [TestCase("GET", "/api/transaction-categories/21/effective-rules")]
    [TestCase("POST", "/api/transaction-categories/21/transactions/query")]
    [TestCase("GET", "/api/transaction-categories/rule-options")]
    [TestCase("POST", "/api/transaction-categories")]
    [TestCase("PUT", "/api/transaction-categories/21")]
    [TestCase("DELETE", "/api/transaction-categories/21")]
    public async Task Endpoint_WithoutAccessToken_ReturnsUnauthorized(string method, string path)
    {
        var response = await Client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task GetBankCategoryIcons_WhenAuthorized_ReturnsSelectedIcons()
    {
        BankTransactionCategoryIcon[] icons = [new("Fuel", "fuel")];
        Factory.TransactionCategorizationService.GetBankCategoryIconsAsync(Arg.Any<CancellationToken>())
            .Returns(icons);

        using var request = AuthorizedRequest(HttpMethod.Get, "/api/transaction-categories/bank-icons");
        using var response = await Client.SendAsync(request);
        var result = await ReadAsync<BankTransactionCategoryIcon[]>(response);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(result.Data, Is.EqualTo(icons));
    }

    [TestCase("fuel")]
    [TestCase(null)]
    public async Task SaveBankCategoryIcon_WhenAuthorized_ForwardsSelection(string? icon)
    {
        var requestBody = new SaveBankTransactionCategoryIconRequest("Fuel", icon);
        var expected = new BankTransactionCategoryIcon("Fuel", icon);
        Factory.TransactionCategorizationService.SaveBankCategoryIconAsync(requestBody, Arg.Any<CancellationToken>())
            .Returns(expected);

        using var request = AuthorizedRequest(HttpMethod.Put, "/api/transaction-categories/bank-icons", requestBody);
        using var response = await Client.SendAsync(request);
        var result = await ReadAsync<BankTransactionCategoryIcon>(response);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(result.Data, Is.EqualTo(expected));
        await Factory.TransactionCategorizationService.Received(1)
            .SaveBankCategoryIconAsync(requestBody, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task SaveBankCategoryIcon_WhenUnknown_ReturnsBadRequest()
    {
        var requestBody = new SaveBankTransactionCategoryIconRequest("Unknown", "fuel");
        Factory.TransactionCategorizationService.SaveBankCategoryIconAsync(requestBody, Arg.Any<CancellationToken>())
            .Returns<BankTransactionCategoryIcon>(_ => throw new InvalidOperationException("Bank category not found."));

        using var request = AuthorizedRequest(HttpMethod.Put, "/api/transaction-categories/bank-icons", requestBody);
        using var response = await Client.SendAsync(request);
        var result = await ReadAsync<object>(response);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(result.Message, Is.EqualTo("Bank category not found."));
    }

    [Test]
    public async Task CustomCategoryCrud_ForwardsNamesAndIdentifiers()
    {
        using var getRequest = AuthorizedRequest(HttpMethod.Get, "/api/transaction-categories/custom");
        var getResponse = await Client.SendAsync(getRequest);
        Assert.That(
            (await ReadAsync<IReadOnlyList<CustomTransactionCategory>>(getResponse)).Data!.Single().Name,
            Is.EqualTo("Food"));

        var create = new SaveCustomTransactionCategoryRequest("Travel");
        using var createRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/transaction-categories/custom",
            create);
        var createResponse = await Client.SendAsync(createRequest);
        Assert.That((await ReadAsync<CustomTransactionCategory>(createResponse)).Data!.Name, Is.EqualTo("Travel"));
        await Factory.FinancialDataService.Received(1).CreateCustomTransactionCategoryAsync(
            create,
            Arg.Any<CancellationToken>());

        var update = new SaveCustomTransactionCategoryRequest("Household");
        using var updateRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/transaction-categories/custom/31",
            update);
        var updateResponse = await Client.SendAsync(updateRequest);
        var updated = (await ReadAsync<CustomTransactionCategory>(updateResponse)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(updated.Id, Is.EqualTo(31));
            Assert.That(updated.Name, Is.EqualTo("Household"));
        });

        using var deleteRequest = AuthorizedRequest(
            HttpMethod.Delete,
            "/api/transaction-categories/custom/31");
        var deleteResponse = await Client.SendAsync(deleteRequest);
        Assert.That(deleteResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await Factory.FinancialDataService.Received(1).DeleteCustomTransactionCategoryAsync(
            31,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task CustomCategoryMutationFailures_ReturnBadRequest()
    {
        Factory.FinancialDataService.CreateCustomTransactionCategoryAsync(
                Arg.Any<SaveCustomTransactionCategoryRequest>(),
                Arg.Any<CancellationToken>())
            .Returns<CustomTransactionCategory>(
                _ => throw new InvalidOperationException("A custom category with this name already exists."));
        using var createRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/transaction-categories/custom",
            new SaveCustomTransactionCategoryRequest("Food"));
        var createResponse = await Client.SendAsync(createRequest);
        Assert.That(createResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(createResponse)).Message,
            Is.EqualTo("A custom category with this name already exists."));

        Factory.FinancialDataService.UpdateCustomTransactionCategoryAsync(
                31,
                Arg.Any<SaveCustomTransactionCategoryRequest>(),
                Arg.Any<CancellationToken>())
            .Returns<CustomTransactionCategory>(
                _ => throw new InvalidOperationException("Custom category was not found."));
        using var updateRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/transaction-categories/custom/31",
            new SaveCustomTransactionCategoryRequest("Missing"));
        var updateResponse = await Client.SendAsync(updateRequest);
        Assert.That(updateResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        Factory.FinancialDataService.DeleteCustomTransactionCategoryAsync(
                31,
                Arg.Any<CancellationToken>())
            .Returns(_ => throw new InvalidOperationException("Category is currently in use."));
        using var deleteRequest = AuthorizedRequest(
            HttpMethod.Delete,
            "/api/transaction-categories/custom/31");
        var deleteResponse = await Client.SendAsync(deleteRequest);
        Assert.That(deleteResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(deleteResponse)).Message,
            Is.EqualTo("Category is currently in use."));
    }

    [Test]
    public async Task CategoryReads_ReturnHierarchyRulesTransactionsAndProviderOptions()
    {
        using var categoriesRequest = AuthorizedRequest(
            HttpMethod.Get,
            "/api/transaction-categories");
        var categoriesResponse = await Client.SendAsync(categoriesRequest);
        var category = (await ReadAsync<IReadOnlyList<TransactionCategory>>(categoriesResponse)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(category.Id, Is.EqualTo(21));
            Assert.That(category.Name, Is.EqualTo("Groceries"));
            Assert.That(category.Icon, Is.EqualTo("cart-shopping"));
            Assert.That(category.Rules.Single().DescriptionValue, Is.EqualTo("CHECKERS"));
            Assert.That(category.Components.Single().Name, Is.EqualTo("Household"));
        });

        using var rulesRequest = AuthorizedRequest(
            HttpMethod.Get,
            "/api/transaction-categories/21/effective-rules");
        var rulesResponse = await Client.SendAsync(rulesRequest);
        Assert.That(
            (await ReadAsync<IReadOnlyList<TransactionCategoryRule>>(rulesResponse)).Data!.Single().Provider,
            Is.EqualTo("capitec"));
        await Factory.TransactionCategorizationService.Received(1).GetEffectiveRulesAsync(
            21,
            Arg.Any<CancellationToken>());

        var filter = new ZInTransactionFilter
        {
            FromDate = new DateTime(2026, 7, 1),
            ToDate = new DateTime(2026, 7, 31),
            MinimumMoneyOut = 500m
        };
        using var queryRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/transaction-categories/21/transactions/query",
            filter);
        var queryResponse = await Client.SendAsync(queryRequest);
        Assert.That(
            (await ReadAsync<ZInTransactionQueryResult>(queryResponse)).Data!.Transactions.Single().MoneyOut,
            Is.EqualTo(845.60m));
        await Factory.TransactionCategorizationService.Received(1).QueryTransactionsAsync(
            21,
            Arg.Is<ZInTransactionFilter>(value =>
                value.FromDate == new DateTime(2026, 7, 1) &&
                value.ToDate == new DateTime(2026, 7, 31) &&
                value.MinimumMoneyOut == 500m),
            Arg.Any<CancellationToken>());

        using var optionsRequest = AuthorizedRequest(
            HttpMethod.Get,
            "/api/transaction-categories/rule-options");
        var optionsResponse = await Client.SendAsync(optionsRequest);
        var option = (await ReadAsync<IReadOnlyList<TransactionCategoryRuleOptions>>(optionsResponse)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(option.Provider, Is.EqualTo("capitec"));
            Assert.That(option.TransactionTypes, Is.EqualTo(new[] { "Groceries" }));
            Assert.That(option.Descriptions, Is.EqualTo(new[] { "CHECKERS" }));
            Assert.That(option.DescriptionsByTransactionType.Single().Descriptions, Is.EqualTo(new[] { "CHECKERS" }));
        });
    }

    [Test]
    public async Task CategoryCreateUpdateDelete_ForwardFullHierarchyRequests()
    {
        var save = new SaveTransactionCategoryRequest(
            "Groceries",
            [new SaveTransactionCategoryRuleRequest(
                "capitec",
                "Groceries",
                "CHECKERS",
                DescriptionMatchType.Contains,
                "Retailers")],
            [22],
            [23],
            null,
            "cart-shopping");
        using var createRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/transaction-categories",
            save);
        var createResponse = await Client.SendAsync(createRequest);
        Assert.That((await ReadAsync<TransactionCategory>(createResponse)).Data!.Name, Is.EqualTo("Groceries"));
        await Factory.TransactionCategorizationService.Received(1).CreateCategoryAsync(
            Arg.Is<SaveTransactionCategoryRequest>(value =>
                value.Name == "Groceries" &&
                value.Icon == "cart-shopping" &&
                value.ComponentCategoryIds.SequenceEqual(new[] { 22 }) &&
                value.ExcludedComponentCategoryIds!.SequenceEqual(new[] { 23 }) &&
                value.Rules.Single().DescriptionValue == "CHECKERS"),
            Arg.Any<CancellationToken>());

        using var updateRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/transaction-categories/21",
            save);
        var updateResponse = await Client.SendAsync(updateRequest);
        Assert.That(updateResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await Factory.TransactionCategorizationService.Received(1).UpdateCategoryAsync(
            21,
            Arg.Any<SaveTransactionCategoryRequest>(),
            Arg.Any<CancellationToken>());

        using var deleteRequest = AuthorizedRequest(
            HttpMethod.Delete,
            "/api/transaction-categories/21");
        var deleteResponse = await Client.SendAsync(deleteRequest);
        Assert.That(deleteResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await Factory.TransactionCategorizationService.Received(1).DeleteCategoryAsync(
            21,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task CategoryCreateAndUpdate_WhenInvalid_ReturnBadRequestMessages()
    {
        Factory.TransactionCategorizationService.CreateCategoryAsync(
                Arg.Any<SaveTransactionCategoryRequest>(),
                Arg.Any<CancellationToken>())
            .Returns<TransactionCategory>(
                _ => throw new InvalidOperationException("Category rules overlap."));
        var save = new SaveTransactionCategoryRequest("Invalid", [], []);
        using var createRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/transaction-categories",
            save);
        var createResponse = await Client.SendAsync(createRequest);
        Assert.That(createResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await ReadAsync<object>(createResponse)).Message, Is.EqualTo("Category rules overlap."));

        Factory.TransactionCategorizationService.UpdateCategoryAsync(
                21,
                Arg.Any<SaveTransactionCategoryRequest>(),
                Arg.Any<CancellationToken>())
            .Returns<TransactionCategory>(
                _ => throw new InvalidOperationException("Circular category hierarchy."));
        using var updateRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/transaction-categories/21",
            save);
        var updateResponse = await Client.SendAsync(updateRequest);
        Assert.That(updateResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(updateResponse)).Message,
            Is.EqualTo("Circular category hierarchy."));
    }
}
