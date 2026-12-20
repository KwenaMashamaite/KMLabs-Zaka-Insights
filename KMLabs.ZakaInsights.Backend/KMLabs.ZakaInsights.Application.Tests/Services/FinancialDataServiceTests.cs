using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.DTOs.Financial;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class FinancialDataServiceTests
{
    private IFinancialProviderAdapter _capitec = null!;
    private IFinancialProviderAdapter _discovery = null!;
    private ISavingsService _savingsService = null!;
    private IUserSettingsService _settingsService = null!;
    private ICustomTransactionCategoryService _categoryService = null!;
    private ITransferRuleService _transferRuleService = null!;
    private FinancialDataService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _capitec = CreateAdapter("Capitec", "Capitec Bank");
        _discovery = CreateAdapter("Discovery", "Discovery Bank");
        _savingsService = Substitute.For<ISavingsService>();
        _settingsService = Substitute.For<IUserSettingsService>();
        _categoryService = Substitute.For<ICustomTransactionCategoryService>();
        _transferRuleService = Substitute.For<ITransferRuleService>();
        _transferRuleService.GetAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<ZInTransferRule>());

        ConfigureEmptyResults(_capitec);
        ConfigureEmptyResults(_discovery);
        _service = new FinancialDataService(
            [_capitec, _discovery],
            _savingsService,
            _settingsService,
            _categoryService,
            _transferRuleService);
    }

    [Test]
    public void Constructor_WithDuplicateProviderKeysIgnoringCase_Throws()
    {
        var duplicate = CreateAdapter("capitec", "Duplicate");

        Assert.Throws<ArgumentException>(
            () => new FinancialDataService(
                [_capitec, duplicate],
                _savingsService,
                _settingsService,
                _categoryService,
                _transferRuleService));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("Unsupported")]
    public void GetAccountsAsync_WithUnsupportedProvider_Throws(string provider)
    {
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.GetAccountsAsync(provider));

        Assert.That(
            exception!.Message,
            Is.EqualTo("The selected financial provider is not supported."));
    }

    [Test]
    public async Task GetAccountsAsync_ProviderLookupIsCaseInsensitiveAndDelegatesToken()
    {
        using var cancellationSource = new CancellationTokenSource();
        var accounts = new[] { CreateAccount("Capitec", "1", "Main") };
        _capitec.GetAccountsAsync(cancellationSource.Token).Returns(accounts);

        var result = await _service.GetAccountsAsync("cApItEc", cancellationSource.Token);

        Assert.That(result, Is.SameAs(accounts));
        await _capitec.Received(1).GetAccountsAsync(cancellationSource.Token);
        await _discovery.DidNotReceive().GetAccountsAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetAccountsAsync_AggregatesAndSortsAllProviders()
    {
        _capitec.GetAccountsAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                CreateAccount("Capitec", "2", "Savings"),
                CreateAccount("Capitec", "1", "Main")
            ]);
        _discovery.GetAccountsAsync(Arg.Any<CancellationToken>())
            .Returns([CreateAccount("Discovery", "3", "Credit")]);

        var result = await _service.GetAccountsAsync();

        Assert.That(
            result.Select(account => $"{account.Provider}:{account.Name}:{account.AccountNumber}"),
            Is.EqualTo(new[]
            {
                "Capitec:Main:1",
                "Capitec:Savings:2",
                "Discovery:Credit:3"
            }));
    }

    [Test]
    public void UpdateAccountAsync_WithNullRequest_ThrowsBeforeProviderLookup()
    {
        Assert.ThrowsAsync<ArgumentNullException>(
            () => _service.UpdateAccountAsync("Unsupported", "1", null!));
    }

    [Test]
    public async Task UpdateAccountAsync_DelegatesExactRequest()
    {
        var request = new UpdateZInAccountRequest("Everyday account");
        var expected = CreateAccount("Capitec", "1", request.Name);
        _capitec.UpdateAccountAsync("1", request, Arg.Any<CancellationToken>())
            .Returns(expected);

        var result = await _service.UpdateAccountAsync("Capitec", "1", request);

        Assert.That(result, Is.SameAs(expected));
    }

    [Test]
    public async Task DeleteAccountAsync_DeletesSavingsDataThenProviderAccount()
    {
        var calls = new List<string>();
        _savingsService.DeleteAccountDataAsync("1", Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                calls.Add("savings");
                return Task.CompletedTask;
            });
        _capitec.DeleteAccountAsync("1", Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                calls.Add("provider");
                return Task.CompletedTask;
            });

        await _service.DeleteAccountAsync("Capitec", "1");

        Assert.That(calls, Is.EqualTo(new[] { "savings", "provider" }));
    }

    [Test]
    public void DeleteAccountAsync_WhenSavingsDeletionFails_DoesNotCallProvider()
    {
        _savingsService.DeleteAccountDataAsync("1", Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("Savings deletion failed.")));

        Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.DeleteAccountAsync("Capitec", "1"));
        _capitec.DidNotReceive().DeleteAccountAsync(
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task DeleteStatementAsync_DelegatesAllArguments()
    {
        var month = new DateTime(2026, 7, 1);
        using var cancellationSource = new CancellationTokenSource();

        await _service.DeleteStatementAsync(
            "Discovery",
            "1234",
            month,
            cancellationSource.Token);

        await _discovery.Received(1).DeleteStatementAsync(
            "1234",
            month,
            cancellationSource.Token);
    }

    [Test]
    public async Task GetCreditUtilizationAsync_DelegatesToSelectedProvider()
    {
        var expected = CreateUtilization(10_000m, (DateTime.Today, 2_000m));
        _capitec.GetCreditUtilizationAsync("1", Arg.Any<CancellationToken>())
            .Returns(expected);

        var result = await _service.GetCreditUtilizationAsync("Capitec", "1");

        Assert.That(result, Is.SameAs(expected));
    }

    [Test]
    public void GetCombinedCreditUtilizationAsync_WithNullRequest_Throws()
    {
        Assert.ThrowsAsync<ArgumentNullException>(
            () => _service.GetCombinedCreditUtilizationAsync(null!));
    }

    [Test]
    public void GetCombinedCreditUtilizationAsync_WithoutValidAccounts_Throws()
    {
        var request = new ZInCombinedCreditUtilizationRequest(
        [
            new ZInCreditAccountReference("", "1"),
            new ZInCreditAccountReference("Capitec", " ")
        ]);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.GetCombinedCreditUtilizationAsync(request));

        Assert.That(
            exception!.Message,
            Is.EqualTo("No credit accounts were supplied for utilization."));
    }

    [Test]
    public async Task GetCombinedCreditUtilizationAsync_DeduplicatesAccountsAndAggregatesDates()
    {
        var firstDate = new DateTime(2026, 7, 1);
        var secondDate = new DateTime(2026, 7, 2);
        _capitec.GetCreditUtilizationAsync("1", Arg.Any<CancellationToken>())
            .Returns(CreateUtilization(10_000m, (firstDate, 2_000m), (secondDate, 2_500m)));
        _discovery.GetCreditUtilizationAsync("2", Arg.Any<CancellationToken>())
            .Returns(CreateUtilization(5_000m, (secondDate, 1_000m)));
        var request = new ZInCombinedCreditUtilizationRequest(
        [
            new ZInCreditAccountReference("Capitec", "1"),
            new ZInCreditAccountReference("capitec", "1"),
            new ZInCreditAccountReference("Discovery", "2")
        ]);

        var result = await _service.GetCombinedCreditUtilizationAsync(request);

        Assert.Multiple(() =>
        {
            Assert.That(result.CreditLimit, Is.EqualTo(15_000m));
            Assert.That(result.TargetPercent, Is.Null);
            Assert.That(result.Points.Select(point => point.Date), Is.EqualTo(new[] { firstDate, secondDate }));
            Assert.That(result.Points.Select(point => point.UtilizedAmount), Is.EqualTo(new[] { 2_000m, 3_500m }));
            Assert.That(result.Points.All(point => point.CreditLimit == 15_000m), Is.True);
        });
        await _capitec.Received(1).GetCreditUtilizationAsync("1", Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task SetCreditUtilizationTargetAsync_DelegatesRequest()
    {
        var request = new UpdateZInUtilizationTargetRequest(30m);
        var expected = CreateUtilization(10_000m);
        _capitec.SetCreditUtilizationTargetAsync("1", request, Arg.Any<CancellationToken>())
            .Returns(expected);

        var result = await _service.SetCreditUtilizationTargetAsync("Capitec", "1", request);

        Assert.That(result, Is.SameAs(expected));
    }

    [Test]
    public void SetCreditUtilizationTargetAsync_WithNullRequest_Throws()
    {
        Assert.ThrowsAsync<ArgumentNullException>(
            () => _service.SetCreditUtilizationTargetAsync("Capitec", "1", null!));
    }

    [Test]
    public async Task QueryTransactionsAsync_ForProvider_DelegatesFilter()
    {
        var filter = new ZInTransactionFilter { Category = "Food" };
        var expected = QueryResult(CreateTransaction("Capitec", 1, "Food"));
        _capitec.QueryTransactionsAsync(filter, Arg.Any<CancellationToken>())
            .Returns(expected);

        var result = await _service.QueryTransactionsAsync("Capitec", filter);

        Assert.That(result, Is.SameAs(expected));
    }

    [Test]
    public void QueryTransactionsAsync_ForProviderWithNullFilter_Throws()
    {
        Assert.ThrowsAsync<ArgumentNullException>(
            () => _service.QueryTransactionsAsync("Capitec", null!));
    }

    [Test]
    public void QueryTransactionsAsync_WithNullMultiProviderRequest_Throws()
    {
        Assert.ThrowsAsync<ArgumentNullException>(
            () => _service.QueryTransactionsAsync((ZInMultiProviderTransactionQueryRequest)null!));
    }

    [Test]
    public async Task GetSystemTransferRulesAsync_ReadsSharedContextSettingsSequentially()
    {
        var activeSettingReads = 0;

        async Task<bool> ReadSettingAsync(bool value)
        {
            var concurrentReads = Interlocked.Increment(ref activeSettingReads);
            try
            {
                if (concurrentReads > 1)
                {
                    throw new InvalidOperationException("Concurrent settings query detected.");
                }

                await Task.Yield();
                return value;
            }
            finally
            {
                Interlocked.Decrement(ref activeSettingReads);
            }
        }

        var expected = new[]
        {
            new ZInSystemTransferRule(
                "discovery-credit-card-overdue-payment",
                "Credit-card overdue payment",
                "Discovery",
                Domain.Financial.TransferRuleType.InterAccount,
                "Source",
                "Destination",
                "Requirements",
                true)
        };
        _settingsService.IsInternalTransferMatchingEnabledAsync(Arg.Any<CancellationToken>())
            .Returns(_ => ReadSettingAsync(true));
        _settingsService.IsCrossBankTransferMatchingEnabledAsync(Arg.Any<CancellationToken>())
            .Returns(_ => ReadSettingAsync(false));
        _transferRuleService.GetSystemAsync(true, false, Arg.Any<CancellationToken>())
            .Returns(expected);

        var result = await _service.GetSystemTransferRulesAsync();

        Assert.That(result, Is.SameAs(expected));
        await _transferRuleService.Received(1)
            .GetSystemAsync(true, false, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task QueryTransactionsAsync_DelegatesEachCompleteProviderRequestAndToken()
    {
        using var cancellationSource = new CancellationTokenSource();
        var capitecFilter = new ZInTransactionFilter
        {
            AccountType = "Transactional",
            AccountNumbers = ["1001", "1002"],
            FromDate = new DateTime(2026, 6, 1),
            ToDate = new DateTime(2026, 6, 30),
            Category = "Groceries",
            Description = "Market",
            CardReference = "1234",
            Flow = ZInTransactionFlow.MoneyOut,
            MinimumAmount = 10m,
            MaximumAmount = 500m,
            MinimumMoneyOut = 20m,
            MaximumMoneyOut = 450m,
            MinimumFee = 1m,
            MaximumFee = 10m,
            MinimumBalance = 100m,
            MaximumBalance = 5_000m
        };
        var discoveryFilter = new ZInTransactionFilter
        {
            AccountType = "Credit Card",
            AccountNumbers = ["2001"],
            FromDate = new DateTime(2026, 7, 1),
            ToDate = new DateTime(2026, 7, 31),
            Category = "Purchase",
            Description = "Fuel",
            Flow = ZInTransactionFlow.MoneyIn,
            MinimumMoneyIn = 50m,
            MaximumMoneyIn = 1_000m
        };
        var request = new ZInMultiProviderTransactionQueryRequest(
        [
            new ZInProviderTransactionQuery("Capitec", capitecFilter),
            new ZInProviderTransactionQuery("", new ZInTransactionFilter()),
            new ZInProviderTransactionQuery("Discovery", discoveryFilter)
        ]);

        await _service.QueryTransactionsAsync(request, cancellationSource.Token);

        await _capitec.Received(1).QueryTransactionsAsync(
            Arg.Is<ZInTransactionFilter>(filter =>
                ReferenceEquals(filter, capitecFilter) &&
                filter.AccountType == "Transactional" &&
                filter.AccountNumbers!.SequenceEqual(new[] { "1001", "1002" }) &&
                filter.FromDate == new DateTime(2026, 6, 1) &&
                filter.ToDate == new DateTime(2026, 6, 30) &&
                filter.Category == "Groceries" &&
                filter.Description == "Market" &&
                filter.CardReference == "1234" &&
                filter.Flow == ZInTransactionFlow.MoneyOut &&
                filter.MinimumAmount == 10m &&
                filter.MaximumAmount == 500m &&
                filter.MinimumMoneyOut == 20m &&
                filter.MaximumMoneyOut == 450m &&
                filter.MinimumFee == 1m &&
                filter.MaximumFee == 10m &&
                filter.MinimumBalance == 100m &&
                filter.MaximumBalance == 5_000m),
            cancellationSource.Token);
        await _discovery.Received(1).QueryTransactionsAsync(
            Arg.Is<ZInTransactionFilter>(filter =>
                ReferenceEquals(filter, discoveryFilter) &&
                filter.AccountType == "Credit Card" &&
                filter.AccountNumbers!.SequenceEqual(new[] { "2001" }) &&
                filter.Category == "Purchase" &&
                filter.Description == "Fuel" &&
                filter.Flow == ZInTransactionFlow.MoneyIn &&
                filter.MinimumMoneyIn == 50m &&
                filter.MaximumMoneyIn == 1_000m),
            cancellationSource.Token);
    }

    [Test]
    public async Task QueryTransactionsAsync_WhenCrossBankMatchingIsDisabled_PreservesDataAndCalculatesSummaries()
    {
        var capitecTransaction = CreateTransaction("capitec", 1, "Transfer") with
        {
            AccountNumber = "1001",
            Description = "Banking app external payment: Discovery Bank Acc",
            OriginalDescription = "Banking app external payment: Discovery Bank Acc",
            MoneyOut = 250m,
            Fee = 5m,
            Balance = 1_500m,
            CardReference = "4321",
            ImportSource = "Statement"
        };
        var discoveryTransaction = CreateTransaction("discovery", 2, "Income") with
        {
            AccountNumber = "2001",
            Date = capitecTransaction.Date.AddDays(2),
            Description = "Incoming transfer",
            OriginalDescription = "Incoming transfer",
            MoneyIn = 250m,
            MoneyOut = null,
            Balance = null,
            ImportSource = "Statement"
        };
        _capitec.QueryTransactionsAsync(
                Arg.Any<ZInTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns(QueryResult(capitecTransaction));
        _discovery.QueryTransactionsAsync(
                Arg.Any<ZInTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns(QueryResult(discoveryTransaction));
        _settingsService.IsCrossBankTransferMatchingEnabledAsync(Arg.Any<CancellationToken>())
            .Returns(false);
        var request = new ZInMultiProviderTransactionQueryRequest(
        [
            new ZInProviderTransactionQuery("Capitec", new ZInTransactionFilter()),
            new ZInProviderTransactionQuery("Discovery", new ZInTransactionFilter())
        ]);

        var result = await _service.QueryTransactionsAsync(request);

        Assert.Multiple(() =>
        {
            Assert.That(result.Transactions, Is.EqualTo(new[] { capitecTransaction, discoveryTransaction }));
            Assert.That(result.Transactions, Has.All.Property("IsMatchedInternalTransfer").False);
            Assert.That(result.Summaries.Single(summary => summary.Name == "Money in").Total, Is.EqualTo(250m));
            Assert.That(result.Summaries.Single(summary => summary.Name == "Money out").Total, Is.EqualTo(250m));
            Assert.That(result.Summaries.Single(summary => summary.Name == "Fees").Total, Is.EqualTo(5m));
            Assert.That(result.Summaries.Single(summary => summary.Name == "Net movement").Total, Is.EqualTo(-5m));
        });
    }

    [Test]
    public async Task QueryTransactionsAsync_PreservesInterAccountMatchesAndExcludesThemFromSummaries()
    {
        var capitecInterAccountOut = CreateTransaction("capitec", 1, "Transfer") with
        {
            Description = "Banking app transfer to savings account: transfer monthly",
            OriginalDescription = "Banking app transfer to savings account: transfer monthly",
            MoneyOut = 125m,
            IsMatchedInternalTransfer = true
        };
        var capitecInterAccountIn = CreateTransaction("capitec", 2, "Transfer") with
        {
            AccountNumber = "5678",
            Date = capitecInterAccountOut.Date,
            Description = "Banking app transfer received from main account: transfer monthly",
            OriginalDescription = "Banking app transfer received from main account: transfer monthly",
            MoneyIn = 125m,
            MoneyOut = null,
            IsMatchedInternalTransfer = true
        };
        var discoveryInterAccountOut = CreateTransaction("discovery", 3, "Transfer") with
        {
            AccountNumber = "00001234",
            Description = "Inter account transfer to account 5678",
            OriginalDescription = "Inter account transfer to account 5678",
            MoneyOut = 75m,
            Balance = null,
            IsMatchedInternalTransfer = true
        };
        var discoveryInterAccountIn = CreateTransaction("discovery", 4, "Transfer") with
        {
            AccountNumber = "00005678",
            Date = discoveryInterAccountOut.Date,
            Description = "Inter account transfer from account 1234",
            OriginalDescription = "Inter account transfer from account 1234",
            MoneyIn = 75m,
            MoneyOut = null,
            Balance = null,
            IsMatchedInternalTransfer = true
        };
        var purchase = CreateTransaction("discovery", 5, "Groceries") with
        {
            MoneyOut = 40m,
            Balance = null
        };
        _capitec.QueryTransactionsAsync(
                Arg.Any<ZInTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns(QueryResult(capitecInterAccountOut, capitecInterAccountIn));
        _discovery.QueryTransactionsAsync(
                Arg.Any<ZInTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns(QueryResult(discoveryInterAccountOut, discoveryInterAccountIn, purchase));
        _settingsService.IsCrossBankTransferMatchingEnabledAsync(Arg.Any<CancellationToken>())
            .Returns(false);
        var request = new ZInMultiProviderTransactionQueryRequest(
        [
            new ZInProviderTransactionQuery("Capitec", new ZInTransactionFilter()),
            new ZInProviderTransactionQuery("Discovery", new ZInTransactionFilter())
        ]);

        var result = await _service.QueryTransactionsAsync(request);

        Assert.Multiple(() =>
        {
            Assert.That(result.Transactions.Select(transaction => transaction.Id), Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
            Assert.That(
                result.Transactions.Where(transaction => transaction.Id is 1 or 2 or 3 or 4),
                Has.All.Property("IsMatchedInternalTransfer").True);
            Assert.That(result.Transactions.Single(transaction => transaction.Id == 5).IsMatchedInternalTransfer, Is.False);
            Assert.That(result.Summaries.Single(summary => summary.Name == "Money in").Total, Is.Zero);
            Assert.That(result.Summaries.Single(summary => summary.Name == "Money out").Total, Is.EqualTo(40m));
            Assert.That(result.Summaries.Single(summary => summary.Name == "Net movement").Total, Is.EqualTo(-40m));
            Assert.That(
                result.Summaries.Single(summary => summary.Name == "Money out").Items.Single(),
                Is.EqualTo(new KMLabs.ZakaInsights.DTOs.Banking.Common.TransactionSummaryItem("Groceries", 40m)));
        });
    }

    [Test]
    public async Task QueryTransactionsAsync_WhenCrossBankMatchingIsEnabled_MarksMatchesAndExcludesThemFromSummaries()
    {
        var outgoing = CreateTransaction("capitec", 1, "Transfer") with
        {
            AccountNumber = "1001",
            Description = "Banking app external payment: Discovery Bank Acc",
            OriginalDescription = "Banking app external payment: Discovery Bank Acc",
            MoneyOut = 250m
        };
        var incoming = CreateTransaction("discovery", 2, "Transfer") with
        {
            AccountNumber = "2001",
            Date = outgoing.Date.AddDays(3),
            Description = "Incoming transfer",
            OriginalDescription = "Incoming transfer",
            MoneyIn = 250m,
            MoneyOut = null,
            Balance = null
        };
        var purchase = CreateTransaction("discovery", 3, "Groceries") with
        {
            AccountNumber = "2001",
            MoneyOut = 80m,
            Balance = null
        };
        _capitec.QueryTransactionsAsync(
                Arg.Any<ZInTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns(QueryResult(outgoing));
        _discovery.QueryTransactionsAsync(
                Arg.Any<ZInTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns(QueryResult(incoming, purchase));
        _settingsService.IsCrossBankTransferMatchingEnabledAsync(Arg.Any<CancellationToken>())
            .Returns(true);
        var request = new ZInMultiProviderTransactionQueryRequest(
        [
            new ZInProviderTransactionQuery("Capitec", new ZInTransactionFilter()),
            new ZInProviderTransactionQuery("Discovery", new ZInTransactionFilter())
        ]);

        var result = await _service.QueryTransactionsAsync(request);

        Assert.Multiple(() =>
        {
            Assert.That(result.Transactions.Select(transaction => transaction.Id), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(
                result.Transactions.Where(transaction => transaction.Id is 1 or 2),
                Has.All.Property("IsMatchedInternalTransfer").True);
            Assert.That(result.Transactions.Single(transaction => transaction.Id == 3).IsMatchedInternalTransfer, Is.False);
            Assert.That(result.Transactions.Single(transaction => transaction.Id == 1).Description, Is.EqualTo(outgoing.Description));
            Assert.That(result.Transactions.Single(transaction => transaction.Id == 2).MoneyIn, Is.EqualTo(250m));
            Assert.That(result.Summaries.Single(summary => summary.Name == "Money in").Total, Is.Zero);
            Assert.That(result.Summaries.Single(summary => summary.Name == "Money out").Total, Is.EqualTo(80m));
            Assert.That(result.Summaries.Single(summary => summary.Name == "Net movement").Total, Is.EqualTo(-80m));
            Assert.That(
                result.Summaries.Single(summary => summary.Name == "Money out").Items.Single().Name,
                Is.EqualTo("Groceries"));
        });
    }

    [TestCase(249, 2, "discovery", "Banking app external payment: Discovery Bank Acc")]
    [TestCase(250, -1, "discovery", "Banking app external payment: Discovery Bank Acc")]
    [TestCase(250, 8, "discovery", "Banking app external payment: Discovery Bank Acc")]
    [TestCase(250, 2, "capitec", "Banking app external payment: Discovery Bank Acc")]
    [TestCase(250, 2, "discovery", "Ordinary external payment")]
    public async Task QueryTransactionsAsync_WhenCrossBankCandidateDoesNotQualify_DoesNotMarkTransactions(
        decimal incomingAmount,
        int settlementDays,
        string incomingProvider,
        string outgoingDescription)
    {
        var outgoing = CreateTransaction("capitec", 1, "Transfer") with
        {
            Description = outgoingDescription,
            OriginalDescription = outgoingDescription,
            MoneyOut = 250m
        };
        var candidate = CreateTransaction(incomingProvider, 2, "Transfer") with
        {
            Date = outgoing.Date.AddDays(settlementDays),
            MoneyIn = incomingAmount,
            MoneyOut = null,
            Balance = null
        };
        _capitec.QueryTransactionsAsync(
                Arg.Any<ZInTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns(QueryResult(outgoing));
        _discovery.QueryTransactionsAsync(
                Arg.Any<ZInTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns(QueryResult(candidate));
        _settingsService.IsCrossBankTransferMatchingEnabledAsync(Arg.Any<CancellationToken>())
            .Returns(true);
        var request = new ZInMultiProviderTransactionQueryRequest(
        [
            new ZInProviderTransactionQuery("Capitec", new ZInTransactionFilter()),
            new ZInProviderTransactionQuery("Discovery", new ZInTransactionFilter())
        ]);

        var result = await _service.QueryTransactionsAsync(request);

        Assert.Multiple(() =>
        {
            Assert.That(result.Transactions, Has.All.Property("IsMatchedInternalTransfer").False);
            Assert.That(
                result.Summaries.Single(summary => summary.Name == "Money in").Total,
                Is.EqualTo(incomingAmount));
            Assert.That(
                result.Summaries.Single(summary => summary.Name == "Money out").Total,
                Is.EqualTo(250m));
            Assert.That(
                result.Summaries.Single(summary => summary.Name == "Net movement").Total,
                Is.EqualTo(incomingAmount - 250m));
        });
    }

    [Test]
    public void QueryTransactionsAsync_WhenSettingsLookupIsCanceled_PropagatesTheExactCancellation()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();
        _settingsService.IsCrossBankTransferMatchingEnabledAsync(cancellationSource.Token)
            .Returns(Task.FromCanceled<bool>(cancellationSource.Token));
        var request = new ZInMultiProviderTransactionQueryRequest([]);

        var exception = Assert.ThrowsAsync<TaskCanceledException>(
            () => _service.QueryTransactionsAsync(request, cancellationSource.Token));

        Assert.That(exception!.CancellationToken, Is.EqualTo(cancellationSource.Token));
    }

    [Test]
    public void QueryTransactionsAsync_WhenAProviderFails_StopsAggregationAndPropagatesTheFailure()
    {
        var failure = new InvalidOperationException("Provider query failed.");
        _capitec.QueryTransactionsAsync(
                Arg.Any<ZInTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromException<ZInTransactionQueryResult>(failure));
        var request = new ZInMultiProviderTransactionQueryRequest(
        [
            new ZInProviderTransactionQuery("Capitec", new ZInTransactionFilter()),
            new ZInProviderTransactionQuery("Discovery", new ZInTransactionFilter())
        ]);

        var actual = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.QueryTransactionsAsync(request));

        Assert.That(actual, Is.SameAs(failure));
        _discovery.DidNotReceive().QueryTransactionsAsync(
            Arg.Any<ZInTransactionFilter>(),
            Arg.Any<CancellationToken>());
        _settingsService.DidNotReceive()
            .IsCrossBankTransferMatchingEnabledAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public void SaveTransactionSplitAsync_WithNullRequest_Throws()
    {
        Assert.ThrowsAsync<ArgumentNullException>(
            () => _service.SaveTransactionSplitAsync("Capitec", 1, null!));
    }

    [Test]
    public async Task SaveTransactionSplitAsync_CreatesDistinctSharedCategoriesBeforeSplit()
    {
        var request = new SaveZInTransactionSplitRequest(
        [
            new SaveZInTransactionSplitChildRequest("One", 60m, "  Groceries "),
            new SaveZInTransactionSplitChildRequest("Two", 40m, "groceries"),
            new SaveZInTransactionSplitChildRequest("Three", 10m, "")
        ]);
        _categoryService.FindCategoryAsync("Groceries", Arg.Any<CancellationToken>())
            .Returns(new CustomTransactionCategory(1, "Groceries", DateTime.UtcNow, DateTime.UtcNow));
        var expected = new[] { CreateTransaction("Capitec", 2, "Groceries") };
        _capitec.SaveTransactionSplitAsync(1, request, Arg.Any<CancellationToken>())
            .Returns(expected);

        var result = await _service.SaveTransactionSplitAsync("Capitec", 1, request);

        Assert.That(result, Is.SameAs(expected));
        await _capitec.Received(1).CreateProviderCategoryAsync(
            Arg.Is<CreateZInProviderCategoryRequest>(item => item.Category == "Groceries"),
            Arg.Any<CancellationToken>());
        await _capitec.Received(1).SaveTransactionSplitAsync(
            1,
            request,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task SaveTransactionSplitAsync_WhenCategoryIsNotShared_DoesNotCreateProviderCategory()
    {
        var request = new SaveZInTransactionSplitRequest(
            [new SaveZInTransactionSplitChildRequest("One", 100m, "Imported")]);
        _categoryService.FindCategoryAsync("Imported", Arg.Any<CancellationToken>())
            .Returns((CustomTransactionCategory?)null);

        await _service.SaveTransactionSplitAsync("Capitec", 1, request);

        await _capitec.DidNotReceive().CreateProviderCategoryAsync(
            Arg.Any<CreateZInProviderCategoryRequest>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task UpdateSplitTransactionAsync_EnsuresCategoryAndDelegates()
    {
        var request = new UpdateZInSplitTransactionRequest("Child", 50m, "Groceries");
        var expected = CreateTransaction("Capitec", 2, "Groceries");
        _categoryService.FindCategoryAsync("Groceries", Arg.Any<CancellationToken>())
            .Returns(new CustomTransactionCategory(1, "Groceries", DateTime.UtcNow, DateTime.UtcNow));
        _capitec.UpdateSplitTransactionAsync(2, request, Arg.Any<CancellationToken>())
            .Returns(expected);

        var result = await _service.UpdateSplitTransactionAsync("Capitec", 2, request);

        Assert.That(result, Is.SameAs(expected));
        await _capitec.Received(1).CreateProviderCategoryAsync(
            Arg.Any<CreateZInProviderCategoryRequest>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task RevertTransactionSplitAsync_Delegates()
    {
        var expected = CreateTransaction("Discovery", 3, "Travel");
        _discovery.RevertTransactionSplitAsync(3, Arg.Any<CancellationToken>())
            .Returns(expected);

        var result = await _service.RevertTransactionSplitAsync("Discovery", 3);

        Assert.That(result, Is.SameAs(expected));
    }

    [Test]
    public async Task DescriptionOverrideOperations_DelegateAllArguments()
    {
        var request = new UpdateZInTransactionDescriptionOverrideRequest("New description", true);
        var expected = CreateTransaction("Capitec", 1, "Food");
        _capitec.UpdateTransactionDescriptionOverrideAsync(1, request, Arg.Any<CancellationToken>())
            .Returns(expected);
        _capitec.ClearTransactionDescriptionOverrideAsync(1, true, Arg.Any<CancellationToken>())
            .Returns(expected);

        var updated = await _service.UpdateTransactionDescriptionOverrideAsync("Capitec", 1, request);
        var cleared = await _service.ClearTransactionDescriptionOverrideAsync("Capitec", 1, true);

        Assert.Multiple(() =>
        {
            Assert.That(updated, Is.SameAs(expected));
            Assert.That(cleared, Is.SameAs(expected));
        });
    }

    [Test]
    public void UpdateTransactionDescriptionOverrideAsync_WithNullRequest_Throws()
    {
        Assert.ThrowsAsync<ArgumentNullException>(
            () => _service.UpdateTransactionDescriptionOverrideAsync("Capitec", 1, null!));
    }

    [Test]
    public async Task SharedCustomCategoryReadAndCreateOperations_Delegate()
    {
        var categories = new[]
        {
            new CustomTransactionCategory(1, "Food", DateTime.UtcNow, DateTime.UtcNow)
        };
        var request = new SaveCustomTransactionCategoryRequest("Food");
        _categoryService.GetCategoriesAsync(Arg.Any<CancellationToken>()).Returns(categories);
        _categoryService.CreateCategoryAsync(request, Arg.Any<CancellationToken>())
            .Returns(categories[0]);

        var read = await _service.GetCustomTransactionCategoriesAsync();
        var created = await _service.CreateCustomTransactionCategoryAsync(request);

        Assert.Multiple(() =>
        {
            Assert.That(read, Is.SameAs(categories));
            Assert.That(created, Is.SameAs(categories[0]));
        });
    }

    [Test]
    public async Task UpdateCustomTransactionCategoryAsync_RenamesExactProviderMatchesThenSharedCategory()
    {
        var existing = new CustomTransactionCategory(1, "Household", DateTime.UtcNow, DateTime.UtcNow);
        var request = new SaveCustomTransactionCategoryRequest("Home");
        var updated = existing with { Name = "Home" };
        _categoryService.GetCategoryAsync(1, Arg.Any<CancellationToken>()).Returns(existing);
        _categoryService.UpdateCategoryAsync(1, request, Arg.Any<CancellationToken>()).Returns(updated);
        _capitec.GetCustomProviderCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns([new ZInProviderCategory(10, "Household")]);
        _discovery.GetCustomProviderCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns([new ZInProviderCategory(20, "household")]);

        var result = await _service.UpdateCustomTransactionCategoryAsync(1, request);

        Assert.That(result, Is.SameAs(updated));
        await _capitec.Received(1).UpdateCustomProviderCategoryAsync(
            10,
            Arg.Is<UpdateZInProviderCategoryRequest>(item => item.Category == "Home"),
            Arg.Any<CancellationToken>());
        await _discovery.DidNotReceive().UpdateCustomProviderCategoryAsync(
            Arg.Any<int>(),
            Arg.Any<UpdateZInProviderCategoryRequest>(),
            Arg.Any<CancellationToken>());
        await _categoryService.Received(1).UpdateCategoryAsync(
            1,
            request,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task UpdateCustomTransactionCategoryAsync_IconOnlyDoesNotTouchProviderRecords()
    {
        var timestamp = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var existing = new CustomTransactionCategory(1, "Household", timestamp, timestamp);
        var request = new SaveCustomTransactionCategoryRequest("Household", "custom-car-wash");
        var updated = existing with { Icon = request.Icon };
        _categoryService.GetCategoryAsync(1, Arg.Any<CancellationToken>()).Returns(existing);
        _categoryService.UpdateCategoryAsync(1, request, Arg.Any<CancellationToken>()).Returns(updated);

        var result = await _service.UpdateCustomTransactionCategoryAsync(1, request);

        Assert.That(result.Icon, Is.EqualTo("custom-car-wash"));
        await _capitec.DidNotReceive().GetCustomProviderCategoriesAsync(Arg.Any<CancellationToken>());
        await _discovery.DidNotReceive().GetCustomProviderCategoriesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public void UpdateCustomTransactionCategoryAsync_WithNullRequest_Throws()
    {
        Assert.ThrowsAsync<ArgumentNullException>(
            () => _service.UpdateCustomTransactionCategoryAsync(1, null!));
    }

    [Test]
    public void UpdateCustomTransactionCategoryAsync_WhenProviderRenameFails_DoesNotRenameSharedCategory()
    {
        var existing = new CustomTransactionCategory(1, "Household", DateTime.UtcNow, DateTime.UtcNow);
        var request = new SaveCustomTransactionCategoryRequest("Home");
        _categoryService.GetCategoryAsync(1, Arg.Any<CancellationToken>()).Returns(existing);
        _capitec.GetCustomProviderCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns([new ZInProviderCategory(10, "Household")]);
        _capitec.UpdateCustomProviderCategoryAsync(
                10,
                Arg.Any<UpdateZInProviderCategoryRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromException<ZInProviderCategory>(
                new InvalidOperationException("Provider rename failed.")));

        Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateCustomTransactionCategoryAsync(1, request));
        _categoryService.DidNotReceive().UpdateCategoryAsync(
            Arg.Any<int>(),
            Arg.Any<SaveCustomTransactionCategoryRequest>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task DeleteCustomTransactionCategoryAsync_DeletesExactProviderMatchesThenSharedCategory()
    {
        var existing = new CustomTransactionCategory(1, "Household", DateTime.UtcNow, DateTime.UtcNow);
        _categoryService.GetCategoryAsync(1, Arg.Any<CancellationToken>()).Returns(existing);
        _capitec.GetCustomProviderCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns([new ZInProviderCategory(10, "Household")]);
        _discovery.GetCustomProviderCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns([new ZInProviderCategory(20, "Other")]);

        await _service.DeleteCustomTransactionCategoryAsync(1);

        await _capitec.Received(1).DeleteCustomProviderCategoryAsync(
            10,
            Arg.Any<CancellationToken>());
        await _discovery.DidNotReceive().DeleteCustomProviderCategoryAsync(
            Arg.Any<int>(),
            Arg.Any<CancellationToken>());
        await _categoryService.Received(1).DeleteCategoryAsync(
            1,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public void DeleteCustomTransactionCategoryAsync_WhenProviderDeleteFails_DoesNotDeleteSharedCategory()
    {
        var existing = new CustomTransactionCategory(1, "Household", DateTime.UtcNow, DateTime.UtcNow);
        _categoryService.GetCategoryAsync(1, Arg.Any<CancellationToken>()).Returns(existing);
        _capitec.GetCustomProviderCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns([new ZInProviderCategory(10, "Household")]);
        _capitec.DeleteCustomProviderCategoryAsync(10, Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("Provider delete failed.")));

        Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.DeleteCustomTransactionCategoryAsync(1));
        _categoryService.DidNotReceive().DeleteCategoryAsync(
            Arg.Any<int>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task UpdateTransactionCategoryOverrideAsync_EnsuresSharedCategoryAndDelegates()
    {
        var request = new UpdateZInTransactionCategoryOverrideRequest("Groceries", true, true);
        var expected = CreateTransaction("Capitec", 1, "Groceries");
        _categoryService.FindCategoryAsync("Groceries", Arg.Any<CancellationToken>())
            .Returns(new CustomTransactionCategory(1, "Groceries", DateTime.UtcNow, DateTime.UtcNow));
        _capitec.UpdateTransactionCategoryOverrideAsync(1, request, Arg.Any<CancellationToken>())
            .Returns(expected);

        var result = await _service.UpdateTransactionCategoryOverrideAsync("Capitec", 1, request);

        Assert.That(result, Is.SameAs(expected));
        await _capitec.Received(1).CreateProviderCategoryAsync(
            Arg.Any<CreateZInProviderCategoryRequest>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public void UpdateTransactionCategoryOverrideAsync_WithNullRequest_Throws()
    {
        Assert.ThrowsAsync<ArgumentNullException>(
            () => _service.UpdateTransactionCategoryOverrideAsync("Capitec", 1, null!));
    }

    [Test]
    public async Task CategoryOverrideClearAndHistoryOperations_Delegate()
    {
        var transaction = CreateTransaction("Discovery", 1, "Travel");
        var history = new[]
        {
            new ZInTransactionOverrideHistoryEntry(1, "Category", "Old", "New", DateTime.UtcNow)
        };
        _discovery.ClearTransactionCategoryOverrideAsync(1, true, Arg.Any<CancellationToken>())
            .Returns(transaction);
        _discovery.GetTransactionOverrideHistoryAsync(1, Arg.Any<CancellationToken>())
            .Returns(history);

        var cleared = await _service.ClearTransactionCategoryOverrideAsync("Discovery", 1, true);
        var result = await _service.GetTransactionOverrideHistoryAsync("Discovery", 1);

        Assert.Multiple(() =>
        {
            Assert.That(cleared, Is.SameAs(transaction));
            Assert.That(result, Is.SameAs(history));
        });
    }

    [Test]
    public async Task GetTransactionOverrideRulesAsync_AggregatesAndSortsAllProviders()
    {
        var newest = DateTime.UtcNow;
        var oldest = newest.AddDays(-1);
        _capitec.GetTransactionOverrideRulesAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new ZInTransactionOverrideRule("Capitec", 1, "Zed", "Food", "Other", oldest)
            ]);
        _discovery.GetTransactionOverrideRulesAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new ZInTransactionOverrideRule("Discovery", 2, "Alpha", "Travel", "Other", newest)
            ]);

        var result = await _service.GetTransactionOverrideRulesAsync();

        Assert.That(result.Select(rule => rule.Id), Is.EqualTo(new[] { 2, 1 }));
    }

    [Test]
    public async Task DeleteTransactionOverrideRuleAsync_Delegates()
    {
        using var cancellationSource = new CancellationTokenSource();

        await _service.DeleteTransactionOverrideRuleAsync(
            "Capitec",
            7,
            cancellationSource.Token);

        await _capitec.Received(1).DeleteTransactionOverrideRuleAsync(
            7,
            cancellationSource.Token);
    }

    [Test]
    public void AggregateAccounts_WhenProviderFails_PropagatesAndStopsFurtherProviders()
    {
        _capitec.GetAccountsAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException<IReadOnlyList<ZInAccount>>(
                new InvalidOperationException("Provider unavailable.")));

        Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.GetAccountsAsync());
        _discovery.DidNotReceive().GetAccountsAsync(Arg.Any<CancellationToken>());
    }

    private static IFinancialProviderAdapter CreateAdapter(
        string key,
        string displayName)
    {
        var adapter = Substitute.For<IFinancialProviderAdapter>();
        adapter.Provider.Returns(new FinancialProvider(key, key, displayName));
        return adapter;
    }

    private static void ConfigureEmptyResults(IFinancialProviderAdapter adapter)
    {
        adapter.GetAccountsAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<ZInAccount>());
        adapter.QueryTransactionsAsync(
                Arg.Any<ZInTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns(QueryResult());
        adapter.SaveTransactionSplitAsync(
                Arg.Any<int>(),
                Arg.Any<SaveZInTransactionSplitRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(Array.Empty<ZInTransaction>());
        adapter.GetCustomProviderCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<ZInProviderCategory>());
        adapter.GetTransactionOverrideRulesAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<ZInTransactionOverrideRule>());
    }

    private static ZInAccount CreateAccount(
        string provider,
        string accountNumber,
        string name) =>
        new(
            provider,
            accountNumber,
            "Account",
            ZInAccountKind.Transactional,
            name,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            [],
            []);

    private static ZInCreditUtilization CreateUtilization(
        decimal creditLimit,
        params (DateTime Date, decimal Amount)[] points) =>
        new(
            creditLimit,
            null,
            points
                .Select(point => new ZInCreditUtilizationPoint(
                    point.Date,
                    point.Amount,
                    creditLimit,
                    null))
                .ToList());

    private static ZInTransaction CreateTransaction(
        string provider,
        int id,
        string category) =>
        new(
            provider,
            id,
            "1234",
            new DateTime(2026, 7, id),
            $"Transaction {id}",
            $"Transaction {id}",
            null,
            category,
            category,
            null,
            null,
            100m,
            null,
            1000m,
            null,
            null);

    private static ZInTransactionQueryResult QueryResult(
        params ZInTransaction[] transactions) =>
        new(transactions, []);
}
