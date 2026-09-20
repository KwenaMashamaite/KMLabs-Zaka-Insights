using AutoMapper;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Loans.CreditCards.Context;
using KMLabs.ZakaInsights.Contracts.Events;
using KMLabs.ZakaInsights.Domain.Providers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class LoanServiceTests
{
    private const string CurrentUserId = "current-user";
    private SqliteConnection _connection = null!;
    private CreditCardsDbContext _db = null!;
    private LoanService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        _db = new CreditCardsDbContext(
            new DbContextOptionsBuilder<CreditCardsDbContext>()
                .UseSqlite(_connection)
                .Options,
            new TestDataEncryptor());
        await _db.Database.EnsureCreatedAsync();

        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(CurrentUserId);
        var mapperConfiguration = new MapperConfiguration(
            configuration =>
            {
                configuration.AddProfile<CreditCardMappingProfile>();
                configuration.AddProfile<LoanMappingProfile>();
            },
            NullLoggerFactory.Instance);
        _service = new LoanService(_db, currentUser, mapperConfiguration.CreateMapper());
    }

    [Test]
    public async Task GetOverviewAsync_MultipleUsers_ReturnsCurrentUserDebtByCategory()
    {
        await _service.HandleAsync(CreateEvent(
            FinancialProviders.CapitecKey,
            "CAP-8467",
            "Global One Credit",
            new DateTime(2026, 5, 31),
            -6_250m,
            null,
            18_750m));
        await _service.HandleAsync(CreateEvent(
            FinancialProviders.DiscoveryKey,
            "DIS-2914",
            "Gold Credit Card",
            new DateTime(2026, 4, 30),
            -12_170.50m,
            40_000m,
            null));
        await _service.HandleAsync(CreateEvent(
            FinancialProviders.DiscoveryKey,
            "OTHER-9999",
            "Other user card",
            new DateTime(2026, 6, 30),
            -9_000m,
            10_000m,
            null) with { UserId = "other-user" });

        var result = await _service.GetOverviewAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.TotalDebt, Is.EqualTo(18_420.50m));
            Assert.That(result.Categories, Has.Count.EqualTo(1));
            Assert.That(result.Categories[0].Category, Is.EqualTo("credit-cards"));
            Assert.That(result.Categories[0].DisplayName, Is.EqualTo("Credit cards"));
            Assert.That(result.Categories[0].AmountOwed, Is.EqualTo(18_420.50m));
            Assert.That(result.Categories[0].Percentage, Is.EqualTo(100m));
        });
    }

    [Test]
    public async Task GetOverviewAsync_NoPositiveDebt_ReturnsEmptyOverview()
    {
        await _service.HandleAsync(CreateEvent(
            FinancialProviders.DiscoveryKey,
            "DIS-2914",
            "Gold Credit Card",
            new DateTime(2026, 4, 30),
            500m,
            40_000m,
            null));

        var result = await _service.GetOverviewAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.TotalDebt, Is.Zero);
            Assert.That(result.Categories, Is.Empty);
        });
    }

    [Test]
    public void GetOverviewAsync_CancelledToken_PropagatesCancellation()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        Assert.ThrowsAsync<OperationCanceledException>(() =>
            _service.GetOverviewAsync(cancellationSource.Token));
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task HandleAsync_CapitecCreditStatement_ComputesAndPersistsCompletePosition()
    {
        var imported = CreateEvent(
            FinancialProviders.CapitecKey,
            "CAP-8467",
            "Global One Credit",
            new DateTime(2026, 5, 31, 0, 0, 0, DateTimeKind.Utc),
            -6_250m,
            creditLimit: null,
            availableBalance: 18_750m);

        await _service.HandleAsync(imported);

        _db.ChangeTracker.Clear();
        var saved = await _db.Accounts.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(saved.UserId, Is.EqualTo(CurrentUserId));
            Assert.That(saved.Provider, Is.EqualTo(FinancialProviders.CapitecKey));
            Assert.That(saved.AccountNumber, Is.EqualTo("CAP-8467"));
            Assert.That(saved.AccountName, Is.EqualTo("Global One Credit"));
            Assert.That(saved.CreditLimit, Is.EqualTo(25_000m));
            Assert.That(saved.AmountOwed, Is.EqualTo(6_250m));
            Assert.That(saved.AvailableCredit, Is.EqualTo(18_750m));
            Assert.That(saved.UtilizationPercent, Is.EqualTo(25m));
            Assert.That(saved.DataThrough, Is.EqualTo(imported.StatementPeriodEnd));
            Assert.That(saved.UpdatedAtUtc, Is.Not.EqualTo(default(DateTime)));
        });
    }

    [Test]
    public async Task HandleAsync_DiscoveryCreditStatement_ComputesSignedBalanceAndPersistsCompletePosition()
    {
        var imported = CreateEvent(
            FinancialProviders.DiscoveryKey,
            "DIS-2914",
            "Gold Credit Card",
            new DateTime(2026, 4, 30, 0, 0, 0, DateTimeKind.Utc),
            -12_170.50m,
            creditLimit: 40_000m,
            availableBalance: null);

        await _service.HandleAsync(imported);

        _db.ChangeTracker.Clear();
        var saved = await _db.Accounts.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(saved.CreditLimit, Is.EqualTo(40_000m));
            Assert.That(saved.AmountOwed, Is.EqualTo(12_170.50m));
            Assert.That(saved.AvailableCredit, Is.EqualTo(27_829.50m));
            Assert.That(saved.UtilizationPercent, Is.EqualTo(30.42625m));
            Assert.That(saved.DataThrough, Is.EqualTo(imported.StatementPeriodEnd));
        });
    }

    [Test]
    public async Task HandleAsync_CreditCardTransactions_UpdatesPositionFromRawActivity()
    {
        await _service.HandleAsync(CreateEvent(
            FinancialProviders.DiscoveryKey,
            "DIS-2914",
            "Gold Credit Card",
            new DateTime(2026, 4, 30),
            -12_170.50m,
            40_000m,
            null));

        await _service.HandleAsync(new CreditCardTransactionsImportedEvent(
            CurrentUserId,
            FinancialProviders.DiscoveryKey,
            "DIS-2914",
            new DateTime(2026, 5, 16),
            DebitAmount: 1_000m,
            CreditAmount: 300m));

        _db.ChangeTracker.Clear();
        var saved = await _db.Accounts.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(saved.AmountOwed, Is.EqualTo(12_870.50m));
            Assert.That(saved.AvailableCredit, Is.EqualTo(27_129.50m));
            Assert.That(saved.UtilizationPercent, Is.EqualTo(12_870.50m / 40_000m * 100m));
            Assert.That(saved.DataThrough, Is.EqualTo(new DateTime(2026, 5, 16, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(saved.UpdatedAtUtc, Is.Not.EqualTo(default(DateTime)));
        });
    }

    [Test]
    public async Task HandleAsync_OlderCreditCardTransactions_AppliesActivityWithoutRollingBackDataThrough()
    {
        await _service.HandleAsync(CreateEvent(
            FinancialProviders.DiscoveryKey,
            "DIS-2914",
            "Gold Credit Card",
            new DateTime(2026, 5, 31),
            -2_000m,
            10_000m,
            null));

        await _service.HandleAsync(new CreditCardTransactionsImportedEvent(
            CurrentUserId,
            FinancialProviders.DiscoveryKey,
            "DIS-2914",
            new DateTime(2026, 5, 15),
            DebitAmount: 250m,
            CreditAmount: 0m));

        _db.ChangeTracker.Clear();
        var saved = await _db.Accounts.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(saved.AmountOwed, Is.EqualTo(2_250m));
            Assert.That(saved.AvailableCredit, Is.EqualTo(7_750m));
            Assert.That(saved.UtilizationPercent, Is.EqualTo(22.5m));
            Assert.That(saved.DataThrough, Is.EqualTo(new DateTime(2026, 5, 31, 0, 0, 0, DateTimeKind.Utc)));
        });
    }

    [Test]
    public void HandleAsync_CreditCardTransactionsWithoutPosition_ThrowsWithoutPersistence()
    {
        var exception = Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.HandleAsync(new CreditCardTransactionsImportedEvent(
                CurrentUserId,
                FinancialProviders.DiscoveryKey,
                "DIS-2914",
                new DateTime(2026, 5, 16),
                DebitAmount: 100m,
                CreditAmount: 0m)));

        Assert.Multiple(() =>
        {
            Assert.That(
                exception!.Message,
                Is.EqualTo("Credit-card position for account 'DIS-2914' was not found."));
            Assert.That(_db.Accounts, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_OlderStatement_DoesNotReplaceLatestPosition()
    {
        await _service.HandleAsync(CreateEvent(
            FinancialProviders.CapitecKey,
            "CAP-8467",
            "Global One Credit",
            new DateTime(2026, 5, 31),
            -6_250m,
            null,
            18_750m));
        var latestUpdatedAt = (await _db.Accounts.SingleAsync()).UpdatedAtUtc;

        await _service.HandleAsync(CreateEvent(
            FinancialProviders.CapitecKey,
            "CAP-8467",
            "Old account name",
            new DateTime(2026, 4, 30),
            -10_000m,
            null,
            5_000m));

        _db.ChangeTracker.Clear();
        var saved = await _db.Accounts.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(saved.AccountName, Is.EqualTo("Global One Credit"));
            Assert.That(saved.CreditLimit, Is.EqualTo(25_000m));
            Assert.That(saved.AmountOwed, Is.EqualTo(6_250m));
            Assert.That(saved.DataThrough, Is.EqualTo(new DateTime(2026, 5, 31, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(saved.UpdatedAtUtc, Is.EqualTo(latestUpdatedAt));
        });
    }

    [Test]
    public async Task GetCreditCardOverviewAsync_MultipleUsers_ReturnsCurrentUserTotalsAndCompleteCards()
    {
        await _service.HandleAsync(CreateEvent(
            FinancialProviders.CapitecKey,
            "CAP-8467",
            "Global One Credit",
            new DateTime(2026, 5, 31),
            -6_250m,
            null,
            18_750m));
        await _service.HandleAsync(CreateEvent(
            FinancialProviders.DiscoveryKey,
            "DIS-2914",
            "Gold Credit Card",
            new DateTime(2026, 4, 30),
            -12_170.50m,
            40_000m,
            null));
        await _service.HandleAsync(CreateEvent(
            FinancialProviders.DiscoveryKey,
            "OTHER-9999",
            "Other user card",
            new DateTime(2026, 6, 30),
            -9_000m,
            10_000m,
            null) with { UserId = "other-user" });

        var result = await _service.GetCreditCardOverviewAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.CombinedCreditLimit, Is.EqualTo(65_000m));
            Assert.That(result.TotalOwed, Is.EqualTo(18_420.50m));
            Assert.That(result.AvailableCredit, Is.EqualTo(46_579.50m));
            Assert.That(result.OverallUtilizationPercent, Is.EqualTo(18_420.50m / 65_000m * 100m));
            Assert.That(result.CreditCards, Has.Count.EqualTo(2));
        });

        var capitec = result.CreditCards.Single(item => item.Provider == FinancialProviders.CapitecKey);
        var discovery = result.CreditCards.Single(item => item.Provider == FinancialProviders.DiscoveryKey);
        Assert.Multiple(() =>
        {
            Assert.That(capitec.ProviderName, Is.EqualTo(FinancialProviders.CapitecDisplayName));
            Assert.That(capitec.MaskedAccountNumber, Is.EqualTo("•••• 8467"));
            Assert.That(capitec.DataThrough, Is.EqualTo(new DateTime(2026, 5, 31, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(discovery.ProviderName, Is.EqualTo(FinancialProviders.DiscoveryDisplayName));
            Assert.That(discovery.MaskedAccountNumber, Is.EqualTo("•••• 2914"));
            Assert.That(discovery.DataThrough, Is.EqualTo(new DateTime(2026, 4, 30, 0, 0, 0, DateTimeKind.Utc)));
        });
    }

    [Test]
    public void HandleAsync_UnsupportedProvider_RejectsEventWithoutPersistence()
    {
        var exception = Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.HandleAsync(CreateEvent(
                "unsupported",
                "CARD-1",
                "Unsupported card",
                new DateTime(2026, 5, 31),
                -500m,
                1_000m,
                null)));

        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Is.EqualTo("Credit-card computation does not support provider 'unsupported'."));
            Assert.That(_db.Accounts, Is.Empty);
        });
    }

    [Test]
    public async Task DeleteUserDataAsync_ExistingPositions_DeletesOnlyRequestedUser()
    {
        await _service.HandleAsync(CreateEvent(
            FinancialProviders.CapitecKey,
            "CAP-8467",
            "Global One Credit",
            new DateTime(2026, 5, 31),
            -6_250m,
            null,
            18_750m));
        await _service.HandleAsync(CreateEvent(
            FinancialProviders.DiscoveryKey,
            "OTHER-9999",
            "Other card",
            new DateTime(2026, 5, 31),
            -100m,
            1_000m,
            null) with { UserId = "other-user" });

        await _service.DeleteUserDataAsync(CurrentUserId);

        _db.ChangeTracker.Clear();
        var remaining = await _db.Accounts.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(remaining.UserId, Is.EqualTo("other-user"));
            Assert.That(remaining.AccountNumber, Is.EqualTo("OTHER-9999"));
        });
    }

    [Test]
    public void HandleAsync_CancelledToken_DoesNotPersistPartialPosition()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        Assert.ThrowsAsync<OperationCanceledException>(() =>
            _service.HandleAsync(CreateEvent(
                FinancialProviders.CapitecKey,
                "CAP-8467",
                "Global One Credit",
                new DateTime(2026, 5, 31),
                -6_250m,
                null,
                18_750m), cancellationSource.Token));

        Assert.That(_db.Accounts, Is.Empty);
    }

    private static CreditCardStatementImportedEvent CreateEvent(
        string provider,
        string accountNumber,
        string accountName,
        DateTime dataThrough,
        decimal closingBalance,
        decimal? creditLimit,
        decimal? availableBalance)
    {
        return new CreditCardStatementImportedEvent(
            CurrentUserId,
            provider,
            accountNumber,
            accountName,
            dataThrough,
            closingBalance,
            creditLimit,
            availableBalance);
    }
}
