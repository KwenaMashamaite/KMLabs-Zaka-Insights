using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Banking.Discovery;
using KMLabs.ZakaInsights.DTOs.Financial;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Adapters;

public sealed class DiscoveryFinancialProviderAdapterTests
{
    private IDiscoveryBankService _bankService = null!;
    private IUserSettingsService _settingsService = null!;
    private DiscoveryFinancialProviderAdapter _adapter = null!;

    [SetUp]
    public void SetUp()
    {
        _bankService = Substitute.For<IDiscoveryBankService>();
        _settingsService = Substitute.For<IUserSettingsService>();
        var mapperConfiguration = new MapperConfiguration(
            configuration => configuration.AddProfile<FinancialMappingProfile>(),
            NullLoggerFactory.Instance);
        _adapter = new DiscoveryFinancialProviderAdapter(
            _bankService,
            mapperConfiguration.CreateMapper(),
            _settingsService);
    }

    [Test]
    public void Provider_ReturnsDiscoveryMetadata()
    {
        Assert.Multiple(() =>
        {
            Assert.That(_adapter.Provider.Key, Is.EqualTo("discovery"));
            Assert.That(_adapter.Provider.DisplayName, Is.EqualTo("Discovery Bank"));
        });
    }

    [Test]
    public async Task AccountOperations_MapAndDelegate()
    {
        var account = new BankAccountInfo("1", "Credit Card", "Card");
        _bankService.GetAccountsAsync(Arg.Any<CancellationToken>()).Returns([account]);
        _bankService.UpdateAccountAsync("1", "Updated", Arg.Any<CancellationToken>())
            .Returns(account with { Name = "Updated" });

        var accounts = await _adapter.GetAccountsAsync(CancellationToken.None);
        var updated = await _adapter.UpdateAccountAsync(
            "1",
            new UpdateZInAccountRequest("Updated"),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(accounts.Single().Provider, Is.EqualTo("discovery"));
            Assert.That(accounts.Single().Kind, Is.EqualTo(ZInAccountKind.Credit));
            Assert.That(updated.Name, Is.EqualTo("Updated"));
        });
    }

    [Test]
    public async Task AccountAndStatementDeletion_Delegate()
    {
        var month = new DateTime(2026, 7, 1);

        await _adapter.DeleteAccountAsync("1", CancellationToken.None);
        await _adapter.DeleteStatementAsync("1", month, CancellationToken.None);

        await _bankService.Received(1).DeleteAccountAsync("1", CancellationToken.None);
        await _bankService.Received(1).DeleteStatementAsync("1", month, CancellationToken.None);
    }

    [Test]
    public async Task CreditUtilizationOperations_MapAndRefresh()
    {
        var info = new BankCreditUtilizationInfo(20_000m, 20m, []);
        _bankService.GetCreditUtilizationAsync("1", Arg.Any<CancellationToken>())
            .Returns(info);

        var initial = await _adapter.GetCreditUtilizationAsync("1", CancellationToken.None);
        var updated = await _adapter.SetCreditUtilizationTargetAsync(
            "1",
            new UpdateZInUtilizationTargetRequest(20m),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(initial.CreditLimit, Is.EqualTo(20_000m));
            Assert.That(updated.TargetPercent, Is.EqualTo(20m));
        });
        await _bankService.Received(1).SetCreditUtilizationTargetAsync(
            "1", 20m, CancellationToken.None);
    }

    [Test]
    public async Task QueryTransactionsAsync_MapsUniversalFilterToDiscoveryFilter()
    {
        DiscoveryBankTransactionFilter? captured = null;
        _bankService.GetTransactionsAsync(
                Arg.Do<DiscoveryBankTransactionFilter>(filter => captured = filter),
                Arg.Any<CancellationToken>())
            .Returns(Array.Empty<DiscoveryBankTransaction>());
        var filter = new ZInTransactionFilter
        {
            AccountType = "Credit Card",
            AccountNumbers = ["1"],
            FromDate = new DateTime(2026, 7, 1),
            ToDate = new DateTime(2026, 7, 31),
            Category = "Purchase",
            Description = "Market",
            CardReference = "1234",
            MinimumAmount = 10m,
            MaximumAmount = 500m,
            Sort = new ZInTransactionSort(
                ZInTransactionSortBy.Flow,
                TransactionSortDirection.Ascending)
        };

        await _adapter.QueryTransactionsAsync(filter, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(captured, Is.Not.Null);
            Assert.That(captured!.IncludeSplitParents, Is.True);
            Assert.That(captured.AccountType, Is.EqualTo("Credit Card"));
            Assert.That(captured.AccountNumbers, Is.EqualTo(new[] { "1" }));
            Assert.That(captured.Type, Is.EqualTo("Purchase"));
            Assert.That(captured.Details, Is.EqualTo("Market"));
            Assert.That(captured.CardNumberMasked, Is.EqualTo("1234"));
            Assert.That(captured.MinimumAmount, Is.EqualTo(10m));
            Assert.That(captured.MaximumAmount, Is.EqualTo(500m));
            Assert.That(captured.Sort.SortBy, Is.EqualTo(DiscoveryBankTransactionSortBy.IsCredit));
            Assert.That(captured.Sort.Direction, Is.EqualTo(TransactionSortDirection.Ascending));
        });
    }

    [Test]
    public async Task QueryTransactionsAsync_MapsCreditAndDebitAndMarksSplitParentNonReportable()
    {
        var parent = CreateTransaction(1, 100m, false) with { IsSplitParent = true };
        var debit = CreateTransaction(2, 60m, false) with { ParentTransactionId = 1 };
        var credit = CreateTransaction(3, 40m, true);
        _bankService.GetTransactionsAsync(
                Arg.Any<DiscoveryBankTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns([parent, debit, credit]);

        var result = await _adapter.QueryTransactionsAsync(
            new ZInTransactionFilter(),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Transactions.Select(transaction => transaction.Id), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(result.Transactions.Single(transaction => transaction.Id == 1).IsReportable, Is.False);
            Assert.That(result.Transactions.Single(transaction => transaction.Id == 2).MoneyOut, Is.EqualTo(60m));
            Assert.That(result.Transactions.Single(transaction => transaction.Id == 3).MoneyIn, Is.EqualTo(40m));
            Assert.That(result.Transactions.All(transaction => transaction.Provider == "discovery"), Is.True);
            Assert.That(
                result.Summaries.Single(summary => summary.Name == "Money out").Total,
                Is.EqualTo(60m));
        });
        await _settingsService.Received(1)
            .IsInternalTransferMatchingEnabledAsync(CancellationToken.None);
    }

    [Test]
    public async Task QueryTransactionsAsync_WhenMatchingIsEnabled_MarksBothSidesOfInternalTransfer()
    {
        var outgoing = CreateTransaction(1, 125m, false) with
        {
            AccountNumber = "00001234",
            Details = "Inter account transfer to account 5678",
            OriginalDetails = "Inter account transfer to account 5678"
        };
        var incoming = CreateTransaction(2, 125m, true) with
        {
            AccountNumber = "00005678",
            Date = outgoing.Date,
            Details = "Inter account transfer from account 1234",
            OriginalDetails = "Inter account transfer from account 1234"
        };
        _bankService.GetTransactionsAsync(
                Arg.Any<DiscoveryBankTransactionFilter>(),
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
    public async Task QueryTransactionsAsync_WithCreditCardOverduePayment_MarksActualMoneyDirections()
    {
        var transactionDate = new DateTime(2026, 9, 29);
        var overduePayment = CreateTransaction(1, 100m, true) with
        {
            AccountNumber = "12190923806",
            Date = transactionDate,
            Type = "Re-direct",
            OriginalType = "Re-direct",
            Details = "Payment of overdue amount",
            OriginalDetails = "Payment of overdue amount"
        };
        var availableBalanceTransfer = CreateTransaction(2, 100m, false) with
        {
            AccountNumber = "11038572320",
            Date = transactionDate,
            Type = "Re-direct",
            OriginalType = "Re-direct",
            Details = "Transfer from available balance to account...3806",
            OriginalDetails = "Transfer from available balance to account...3806"
        };
        _bankService.GetTransactionsAsync(
                Arg.Any<DiscoveryBankTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns([overduePayment, availableBalanceTransfer]);
        _settingsService.IsInternalTransferMatchingEnabledAsync(Arg.Any<CancellationToken>())
            .Returns(true);

        var result = await _adapter.QueryTransactionsAsync(
            new ZInTransactionFilter(),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Transactions, Has.All.Property("IsMatchedInternalTransfer").True);
            Assert.That(result.Transactions.Single(transaction => transaction.Id == 1).MoneyIn, Is.EqualTo(100m));
            Assert.That(result.Transactions.Single(transaction => transaction.Id == 2).MoneyOut, Is.EqualTo(100m));
            Assert.That(result.Summaries, Has.All.Property("Total").EqualTo(0m));
        });
    }

    [Test]
    public async Task QueryTransactionsAsync_WhenInterAccountMatchingIsDisabled_DoesNotMarkEligiblePair()
    {
        var outgoing = CreateTransaction(1, 125m, false) with
        {
            AccountNumber = "00001234",
            Details = "Inter account transfer to account 5678",
            OriginalDetails = "Inter account transfer to account 5678"
        };
        var incoming = CreateTransaction(2, 125m, true) with
        {
            AccountNumber = "00005678",
            Date = outgoing.Date,
            Details = "Inter account transfer from account 1234",
            OriginalDetails = "Inter account transfer from account 1234"
        };
        _bankService.GetTransactionsAsync(
                Arg.Any<DiscoveryBankTransactionFilter>(),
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

    [TestCase(124, 0, "00005678", "1234")]
    [TestCase(125, 1, "00005678", "1234")]
    [TestCase(125, 0, "00001234", "1234")]
    [TestCase(125, 0, "00005678", "9999")]
    public async Task QueryTransactionsAsync_WhenInterAccountCandidateDoesNotQualify_DoesNotMarkPair(
        decimal incomingAmount,
        int incomingDayOffset,
        string incomingAccount,
        string incomingReferencedAccount)
    {
        var outgoing = CreateTransaction(1, 125m, false) with
        {
            AccountNumber = "00001234",
            Details = "Inter account transfer to account 5678",
            OriginalDetails = "Inter account transfer to account 5678"
        };
        var incomingDescription = $"Inter account transfer from account {incomingReferencedAccount}";
        var incoming = CreateTransaction(2, incomingAmount, true) with
        {
            AccountNumber = incomingAccount,
            Date = outgoing.Date.AddDays(incomingDayOffset),
            Details = incomingDescription,
            OriginalDetails = incomingDescription
        };
        _bankService.GetTransactionsAsync(
                Arg.Any<DiscoveryBankTransactionFilter>(),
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
                Arg.Any<DiscoveryBankTransactionFilter>(),
                cancellationSource.Token)
            .Returns(Array.Empty<DiscoveryBankTransaction>());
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
                20m,
                Arg.Any<CancellationToken>())
            .Returns(Task.FromException(failure));

        var actual = Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _adapter.SetCreditUtilizationTargetAsync(
                "1",
                new UpdateZInUtilizationTargetRequest(20m),
                CancellationToken.None));

        Assert.That(actual, Is.SameAs(failure));
        _bankService.DidNotReceive()
            .GetCreditUtilizationAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task SplitOperations_DelegateAndMap()
    {
        var saveRequest = new SaveZInTransactionSplitRequest(
            [new SaveZInTransactionSplitChildRequest("Child", 100m, "Purchase")]);
        var updateRequest = new UpdateZInSplitTransactionRequest("Updated", 100m, "Purchase");
        var child = CreateTransaction(2, 100m, false) with { ParentTransactionId = 1 };
        _bankService.SaveTransactionSplitAsync(1, saveRequest.Children, Arg.Any<CancellationToken>(), false)
            .Returns([child]);
        _bankService.UpdateSplitTransactionAsync(2, updateRequest, Arg.Any<CancellationToken>())
            .Returns(child);
        _bankService.RevertTransactionSplitAsync(1, Arg.Any<CancellationToken>())
            .Returns(CreateTransaction(1, 100m, false));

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
    public async Task DescriptionAndCategoryOverrides_DelegateFlagsAndMap()
    {
        var transaction = CreateTransaction(1, 100m, false);
        _bankService.UpdateTransactionDescriptionOverrideAsync(
                1, "Updated", true, Arg.Any<CancellationToken>())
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
            1,
            new UpdateZInTransactionDescriptionOverrideRequest("Updated", true),
            CancellationToken.None);
        var clearedDescription = await _adapter.ClearTransactionDescriptionOverrideAsync(
            1, true, CancellationToken.None);
        var category = await _adapter.UpdateTransactionCategoryOverrideAsync(
            1,
            new UpdateZInTransactionCategoryOverrideRequest("Groceries", true, true),
            CancellationToken.None);
        var clearedCategory = await _adapter.ClearTransactionCategoryOverrideAsync(
            1, true, CancellationToken.None);

        Assert.That(
            new[] { description.Id, clearedDescription.Id, category.Id, clearedCategory.Id },
            Is.All.EqualTo(1));
    }

    [Test]
    public async Task CategoryAndAuditOperations_DelegateWithoutTransformation()
    {
        var categories = new[] { new ZInProviderCategory(1, "Food") };
        var history = new[]
        {
            new ZInTransactionOverrideHistoryEntry(1, "Category", "Old", "New", DateTime.UtcNow)
        };
        var rules = new[]
        {
            new ZInTransactionOverrideRule("Discovery", 1, "Market", "Purchase", "Food", DateTime.UtcNow)
        };
        _bankService.CreateTransactionCategoryAsync("Food", Arg.Any<CancellationToken>())
            .Returns("Food");
        _bankService.GetCustomTransactionCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns(categories);
        _bankService.UpdateCustomTransactionCategoryAsync(1, "Groceries", Arg.Any<CancellationToken>())
            .Returns(new ZInProviderCategory(1, "Groceries"));
        _bankService.GetTransactionOverrideHistoryAsync(1, Arg.Any<CancellationToken>())
            .Returns(history);
        _bankService.GetTransactionOverrideRulesAsync(Arg.Any<CancellationToken>())
            .Returns(rules);

        var created = await _adapter.CreateProviderCategoryAsync(
            new CreateZInProviderCategoryRequest("Food"), CancellationToken.None);
        var read = await _adapter.GetCustomProviderCategoriesAsync(CancellationToken.None);
        var updated = await _adapter.UpdateCustomProviderCategoryAsync(
            1, new UpdateZInProviderCategoryRequest("Groceries"), CancellationToken.None);
        var actualHistory = await _adapter.GetTransactionOverrideHistoryAsync(1, CancellationToken.None);
        var actualRules = await _adapter.GetTransactionOverrideRulesAsync(CancellationToken.None);
        await _adapter.DeleteCustomProviderCategoryAsync(1, CancellationToken.None);
        await _adapter.DeleteTransactionOverrideRuleAsync(1, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(created, Is.EqualTo("Food"));
            Assert.That(read, Is.SameAs(categories));
            Assert.That(updated.Name, Is.EqualTo("Groceries"));
            Assert.That(actualHistory, Is.SameAs(history));
            Assert.That(actualRules, Is.SameAs(rules));
        });
    }

    private static DiscoveryBankTransaction CreateTransaction(
        int id,
        decimal amount,
        bool isCredit) =>
        new(
            id,
            "1234",
            new DateTime(2026, 7, Math.Min(id, 28)),
            "Purchase",
            "Purchase",
            null,
            null,
            $"Transaction {id}",
            $"Transaction {id}",
            null,
            "Statement",
            amount,
            isCredit);
}
