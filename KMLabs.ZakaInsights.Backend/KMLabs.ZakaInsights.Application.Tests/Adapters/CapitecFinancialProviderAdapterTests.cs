using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Financial;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Adapters;

public sealed class CapitecFinancialProviderAdapterTests
{
    private ICapitecBankService _bankService = null!;
    private IUserSettingsService _settingsService = null!;
    private CapitecFinancialProviderAdapter _adapter = null!;

    [SetUp]
    public void SetUp()
    {
        _bankService = Substitute.For<ICapitecBankService>();
        _settingsService = Substitute.For<IUserSettingsService>();
        var mapperConfiguration = new MapperConfiguration(
            configuration => configuration.AddProfile<FinancialMappingProfile>(),
            NullLoggerFactory.Instance);
        _adapter = new CapitecFinancialProviderAdapter(
            _bankService,
            mapperConfiguration.CreateMapper(),
            _settingsService);
    }

    [Test]
    public void Provider_ReturnsCapitecMetadata()
    {
        Assert.Multiple(() =>
        {
            Assert.That(_adapter.Provider.Key, Is.EqualTo("capitec"));
            Assert.That(_adapter.Provider.DisplayName, Is.EqualTo("Capitec Bank"));
        });
    }

    [Test]
    public async Task GetAccountsAsync_MapsProviderAndAccountKind()
    {
        _bankService.GetAccountsAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new BankAccountInfo("1", "Credit Card", "Card"),
                new BankAccountInfo("2", "Savings", "Emergency")
            ]);

        var result = await _adapter.GetAccountsAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Select(account => account.Provider), Is.All.EqualTo("capitec"));
            Assert.That(result.Select(account => account.Kind), Is.EqualTo(
                new[] { ZInAccountKind.Credit, ZInAccountKind.Savings }));
        });
    }

    [Test]
    public async Task UpdateAccountAsync_DelegatesNameAndMapsResult()
    {
        var request = new UpdateZInAccountRequest("Daily account");
        _bankService.UpdateAccountAsync("1", request.Name, Arg.Any<CancellationToken>())
            .Returns(new BankAccountInfo("1", "Transactional", request.Name));

        var result = await _adapter.UpdateAccountAsync("1", request, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Provider, Is.EqualTo("capitec"));
            Assert.That(result.Name, Is.EqualTo(request.Name));
        });
    }

    [Test]
    public async Task AccountDeletionOperations_DelegateAllArguments()
    {
        var month = new DateTime(2026, 7, 1);
        using var cancellationSource = new CancellationTokenSource();

        await _adapter.DeleteAccountAsync("1", cancellationSource.Token);
        await _adapter.DeleteStatementAsync("1", month, cancellationSource.Token);

        await _bankService.Received(1).DeleteAccountAsync("1", cancellationSource.Token);
        await _bankService.Received(1).DeleteStatementAsync("1", month, cancellationSource.Token);
    }

    [Test]
    public async Task CreditUtilizationOperations_MapValuesAndRefreshAfterTargetUpdate()
    {
        var info = new BankCreditUtilizationInfo(
            10_000m,
            25m,
            [new BankCreditUtilizationPoint(new DateTime(2026, 7, 1), 2_000m)]);
        _bankService.GetCreditUtilizationAsync("1", Arg.Any<CancellationToken>())
            .Returns(info);
        var request = new UpdateZInUtilizationTargetRequest(25m);

        var initial = await _adapter.GetCreditUtilizationAsync("1", CancellationToken.None);
        var updated = await _adapter.SetCreditUtilizationTargetAsync(
            "1",
            request,
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(initial.CreditLimit, Is.EqualTo(10_000m));
            Assert.That(initial.Points.Single().TargetAmount, Is.EqualTo(2_500m));
            Assert.That(updated.TargetPercent, Is.EqualTo(25m));
        });
        await _bankService.Received(1).SetCreditUtilizationTargetAsync(
            "1",
            25m,
            CancellationToken.None);
        await _bankService.Received(2).GetCreditUtilizationAsync(
            "1",
            CancellationToken.None);
    }

    [Test]
    public async Task QueryTransactionsAsync_MapsUniversalFilterToCapitecFilter()
    {
        CapitecBankTransactionFilter? captured = null;
        _bankService.GetTransactionsAsync(
                Arg.Do<CapitecBankTransactionFilter>(filter => captured = filter),
                Arg.Any<CancellationToken>())
            .Returns(Array.Empty<CapitecBankTransaction>());
        var filter = new ZInTransactionFilter
        {
            AccountType = "Main Transactional",
            AccountNumbers = ["1"],
            FromDate = new DateTime(2026, 7, 1),
            ToDate = new DateTime(2026, 7, 31),
            Category = "Food",
            Description = "Market",
            Flow = ZInTransactionFlow.MoneyOut,
            MinimumAmount = 10m,
            MaximumAmount = 500m,
            MinimumFee = 1m,
            MaximumBalance = 5_000m,
            Sort = new ZInTransactionSort(
                ZInTransactionSortBy.Category,
                TransactionSortDirection.Ascending)
        };

        await _adapter.QueryTransactionsAsync(filter, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(captured, Is.Not.Null);
            Assert.That(captured!.IncludeSplitParents, Is.True);
            Assert.That(captured.AccountType, Is.EqualTo("transa"));
            Assert.That(captured.AccountNumbers, Is.EqualTo(new[] { "1" }));
            Assert.That(captured.Classification, Is.EqualTo("Food"));
            Assert.That(captured.Description, Is.EqualTo("Market"));
            Assert.That(captured.MinimumMoneyOut, Is.EqualTo(10m));
            Assert.That(captured.MaximumMoneyOut, Is.EqualTo(500m));
            Assert.That(captured.MinimumFee, Is.EqualTo(1m));
            Assert.That(captured.MaximumBalance, Is.EqualTo(5_000m));
            Assert.That(captured.Sort.SortBy, Is.EqualTo(CapitecBankTransactionSortBy.Classification));
            Assert.That(captured.Sort.Direction, Is.EqualTo(TransactionSortDirection.Ascending));
        });
    }

    [Test]
    public async Task QueryTransactionsAsync_MapsAbsoluteValuesAndMarksSplitParentNonReportable()
    {
        var parent = CreateTransaction(1, "Parent", "Food", -100m) with
        {
            Fee = -5m,
            IsSplitParent = true
        };
        var child = CreateTransaction(2, "Child", "Food", -100m) with
        {
            Fee = -5m,
            ParentTransactionId = 1
        };
        _bankService.GetTransactionsAsync(
                Arg.Any<CapitecBankTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns([parent, child]);

        var result = await _adapter.QueryTransactionsAsync(
            new ZInTransactionFilter(),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Transactions.Select(transaction => transaction.Id), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(result.Transactions.All(transaction => transaction.Provider == "capitec"), Is.True);
            Assert.That(result.Transactions.Single(transaction => transaction.Id == 1).IsReportable, Is.False);
            Assert.That(result.Transactions.Single(transaction => transaction.Id == 1).Fee, Is.EqualTo(5m));
            Assert.That(result.Transactions.Single(transaction => transaction.Id == 2).MoneyOut, Is.EqualTo(100m));
            Assert.That(result.Transactions.Single(transaction => transaction.Id == 2).Fee, Is.Null);
            Assert.That(result.Transactions.Single(transaction => transaction.Id == 2).Balance, Is.Null);
            Assert.That(
                result.Summaries.Single(summary => summary.Name == "Money out").Total,
                Is.EqualTo(100m));
            Assert.That(
                result.Summaries.Single(summary => summary.Name == "Fees").Total,
                Is.EqualTo(5m));
            Assert.That(
                result.Summaries.Single(summary => summary.Name == "Net movement").Total,
                Is.EqualTo(-105m));
        });
        await _settingsService.Received(1)
            .IsInternalTransferMatchingEnabledAsync(CancellationToken.None);
    }

    [Test]
    public async Task QueryTransactionsAsync_WhenMatchingIsEnabled_MarksBothSidesOfInternalTransfer()
    {
        var outgoing = CreateTransaction(
            1,
            "Banking app transfer to savings account: transfer monthly",
            "Transfer",
            -125m);
        var incoming = CreateTransaction(
            2,
            "Banking app transfer received from main account: transfer monthly",
            "Transfer",
            0m) with
        {
            AccountNumber = "5678",
            Date = outgoing.Date,
            MoneyIn = 125m,
            MoneyOut = null
        };
        _bankService.GetTransactionsAsync(
                Arg.Any<CapitecBankTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns([outgoing, incoming]);
        _settingsService.IsInternalTransferMatchingEnabledAsync(Arg.Any<CancellationToken>())
            .Returns(true);

        var result = await _adapter.QueryTransactionsAsync(
            new ZInTransactionFilter(),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Transactions, Has.All.Property("IsMatchedInternalTransfer").True);
            Assert.That(result.Summaries, Has.All.Property("Total").EqualTo(0m));
        });
    }

    [Test]
    public async Task QueryTransactionsAsync_WhenInterAccountMatchingIsDisabled_DoesNotMarkEligiblePair()
    {
        var outgoing = CreateTransaction(
            1,
            "Banking app transfer to savings account: transfer monthly",
            "Transfer",
            -125m);
        var incoming = CreateTransaction(
            2,
            "Banking app transfer received from main account: transfer monthly",
            "Transfer",
            0m) with
        {
            AccountNumber = "5678",
            Date = outgoing.Date,
            MoneyIn = 125m,
            MoneyOut = null
        };
        _bankService.GetTransactionsAsync(
                Arg.Any<CapitecBankTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns([outgoing, incoming]);
        _settingsService.IsInternalTransferMatchingEnabledAsync(Arg.Any<CancellationToken>())
            .Returns(false);

        var result = await _adapter.QueryTransactionsAsync(
            new ZInTransactionFilter(),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Transactions, Has.All.Property("IsMatchedInternalTransfer").False);
            Assert.That(result.Summaries.Single(summary => summary.Name == "Money in").Total, Is.EqualTo(125m));
            Assert.That(result.Summaries.Single(summary => summary.Name == "Money out").Total, Is.EqualTo(125m));
            Assert.That(result.Summaries.Single(summary => summary.Name == "Net movement").Total, Is.Zero);
        });
    }

    [TestCase(124, 0, "5678", "monthly")]
    [TestCase(125, 1, "5678", "monthly")]
    [TestCase(125, 0, "1234", "monthly")]
    [TestCase(125, 0, "5678", "different")]
    public async Task QueryTransactionsAsync_WhenInterAccountCandidateDoesNotQualify_DoesNotMarkPair(
        decimal incomingAmount,
        int incomingDayOffset,
        string incomingAccount,
        string incomingReference)
    {
        var outgoing = CreateTransaction(
            1,
            "Banking app transfer to savings account: transfer monthly",
            "Transfer",
            -125m);
        var incoming = CreateTransaction(
            2,
            $"Banking app transfer received from main account: transfer {incomingReference}",
            "Transfer",
            0m) with
        {
            AccountNumber = incomingAccount,
            Date = outgoing.Date.AddDays(incomingDayOffset),
            MoneyIn = incomingAmount,
            MoneyOut = null
        };
        _bankService.GetTransactionsAsync(
                Arg.Any<CapitecBankTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns([outgoing, incoming]);
        _settingsService.IsInternalTransferMatchingEnabledAsync(Arg.Any<CancellationToken>())
            .Returns(true);

        var result = await _adapter.QueryTransactionsAsync(
            new ZInTransactionFilter(),
            CancellationToken.None);

        Assert.That(result.Transactions, Has.All.Property("IsMatchedInternalTransfer").False);
    }

    [Test]
    public void QueryTransactionsAsync_WhenSettingsLookupIsCanceled_PropagatesCancellation()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();
        _bankService.GetTransactionsAsync(
                Arg.Any<CapitecBankTransactionFilter>(),
                cancellationSource.Token)
            .Returns(Array.Empty<CapitecBankTransaction>());
        _settingsService.IsInternalTransferMatchingEnabledAsync(cancellationSource.Token)
            .Returns(Task.FromCanceled<bool>(cancellationSource.Token));

        Assert.That(
            async () => await _adapter.QueryTransactionsAsync(
                new ZInTransactionFilter(),
                cancellationSource.Token),
            Throws.InstanceOf<OperationCanceledException>());
    }

    [Test]
    public void SetCreditUtilizationTargetAsync_WhenUpdateFails_DoesNotRefresh()
    {
        var failure = new InvalidOperationException("Provider update failed.");
        _bankService.SetCreditUtilizationTargetAsync(
                "1",
                25m,
                Arg.Any<CancellationToken>())
            .Returns(Task.FromException(failure));

        var actual = Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _adapter.SetCreditUtilizationTargetAsync(
                "1",
                new UpdateZInUtilizationTargetRequest(25m),
                CancellationToken.None));

        Assert.That(actual, Is.SameAs(failure));
        _bankService.DidNotReceive()
            .GetCreditUtilizationAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task SplitOperations_DelegateAndMapTransactions()
    {
        var saveRequest = new SaveZInTransactionSplitRequest(
            [new SaveZInTransactionSplitChildRequest("Child", 100m, "Food")]);
        var updateRequest = new UpdateZInSplitTransactionRequest("Updated", 100m, "Food");
        var child = CreateTransaction(2, "Child", "Food", -100m) with { ParentTransactionId = 1 };
        _bankService.SaveTransactionSplitAsync(1, saveRequest.Children, Arg.Any<CancellationToken>(), false)
            .Returns([child]);
        _bankService.UpdateSplitTransactionAsync(2, updateRequest, Arg.Any<CancellationToken>())
            .Returns(child);
        _bankService.RevertTransactionSplitAsync(1, Arg.Any<CancellationToken>())
            .Returns(CreateTransaction(1, "Parent", "Food", -100m));

        var saved = await _adapter.SaveTransactionSplitAsync(1, saveRequest, CancellationToken.None);
        var updated = await _adapter.UpdateSplitTransactionAsync(2, updateRequest, CancellationToken.None);
        var reverted = await _adapter.RevertTransactionSplitAsync(1, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(saved.Single().ParentTransactionId, Is.EqualTo(1));
            Assert.That(updated.Id, Is.EqualTo(2));
            Assert.That(reverted.Id, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task OverrideOperations_DelegateFlagsAndMapTransactions()
    {
        var transaction = CreateTransaction(1, "Purchase", "Food", -100m);
        var descriptionRequest = new UpdateZInTransactionDescriptionOverrideRequest("Market", true);
        var categoryRequest = new UpdateZInTransactionCategoryOverrideRequest("Groceries", true, true);
        _bankService.UpdateTransactionDescriptionOverrideAsync(
                1, "Market", true, Arg.Any<CancellationToken>())
            .Returns(transaction);
        _bankService.ClearTransactionDescriptionOverrideAsync(
                1, true, Arg.Any<CancellationToken>())
            .Returns(transaction);
        _bankService.UpdateTransactionCategoryOverrideAsync(
                1, "Groceries", true, true, Arg.Any<CancellationToken>())
            .Returns(transaction);
        _bankService.ClearTransactionCategoryOverrideAsync(
                1, true, Arg.Any<CancellationToken>())
            .Returns(transaction);

        var description = await _adapter.UpdateTransactionDescriptionOverrideAsync(
            1, descriptionRequest, CancellationToken.None);
        var clearedDescription = await _adapter.ClearTransactionDescriptionOverrideAsync(
            1, true, CancellationToken.None);
        var category = await _adapter.UpdateTransactionCategoryOverrideAsync(
            1, categoryRequest, CancellationToken.None);
        var clearedCategory = await _adapter.ClearTransactionCategoryOverrideAsync(
            1, true, CancellationToken.None);

        Assert.That(
            new[] { description.Id, clearedDescription.Id, category.Id, clearedCategory.Id },
            Is.All.EqualTo(1));
    }

    [Test]
    public async Task ProviderCategoryOperations_DelegateExactValues()
    {
        var categories = new[] { new ZInProviderCategory(1, "Food") };
        _bankService.CreateTransactionCategoryAsync("Food", Arg.Any<CancellationToken>())
            .Returns("Food");
        _bankService.GetCustomTransactionCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns(categories);
        _bankService.UpdateCustomTransactionCategoryAsync(1, "Groceries", Arg.Any<CancellationToken>())
            .Returns(new ZInProviderCategory(1, "Groceries"));

        var created = await _adapter.CreateProviderCategoryAsync(
            new CreateZInProviderCategoryRequest("Food"), CancellationToken.None);
        var read = await _adapter.GetCustomProviderCategoriesAsync(CancellationToken.None);
        var updated = await _adapter.UpdateCustomProviderCategoryAsync(
            1, new UpdateZInProviderCategoryRequest("Groceries"), CancellationToken.None);
        await _adapter.DeleteCustomProviderCategoryAsync(1, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(created, Is.EqualTo("Food"));
            Assert.That(read, Is.SameAs(categories));
            Assert.That(updated.Name, Is.EqualTo("Groceries"));
        });
        await _bankService.Received(1).DeleteCustomTransactionCategoryAsync(
            1, CancellationToken.None);
    }

    [Test]
    public async Task OverrideAuditOperations_DelegateWithoutTransformation()
    {
        var history = new[]
        {
            new ZInTransactionOverrideHistoryEntry(1, "Category", "Old", "New", DateTime.UtcNow)
        };
        var rules = new[]
        {
            new ZInTransactionOverrideRule("Capitec", 1, "Market", "Food", "Groceries", DateTime.UtcNow)
        };
        _bankService.GetTransactionOverrideHistoryAsync(1, Arg.Any<CancellationToken>())
            .Returns(history);
        _bankService.GetTransactionOverrideRulesAsync(Arg.Any<CancellationToken>())
            .Returns(rules);

        var actualHistory = await _adapter.GetTransactionOverrideHistoryAsync(1, CancellationToken.None);
        var actualRules = await _adapter.GetTransactionOverrideRulesAsync(CancellationToken.None);
        await _adapter.DeleteTransactionOverrideRuleAsync(1, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(actualHistory, Is.SameAs(history));
            Assert.That(actualRules, Is.SameAs(rules));
        });
        await _bankService.Received(1).DeleteTransactionOverrideRuleAsync(
            1, CancellationToken.None);
    }

    private static CapitecBankTransaction CreateTransaction(
        int id,
        string description,
        string classification,
        decimal moneyOut) =>
        new(
            id,
            "1234",
            new DateTime(2026, 7, Math.Min(id, 28)),
            description,
            description,
            null,
            classification,
            classification,
            null,
            null,
            moneyOut,
            null,
            1000m);
}
