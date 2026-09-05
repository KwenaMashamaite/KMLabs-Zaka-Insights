using AutoMapper;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Savings.Context;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Savings;
using KMLabs.ZakaInsights.Domain.Providers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SavingsGoalEntity = KMLabs.ZakaInsights.DataAccess.Savings.Entities.SavingsGoal;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class SavingsServiceTests
{
    private const string CurrentUserId = "current-user";
    private const string AccountNumber = "SAVE-001";

    private SqliteConnection _connection = null!;
    private SavingsDbContext _db = null!;
    private IFinancialProviderAdapter _provider = null!;
    private SavingsService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        _db = new SavingsDbContext(
            new DbContextOptionsBuilder<SavingsDbContext>()
                .UseSqlite(_connection)
                .Options,
            new TestDataEncryptor());
        await _db.Database.EnsureCreatedAsync();

        _provider = Substitute.For<IFinancialProviderAdapter>();
        _provider.Provider.Returns(FinancialProviders.Discovery);
        _provider.GetAccountsAsync(Arg.Any<CancellationToken>())
            .Returns([CreateSavingsAccount()]);

        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(CurrentUserId);
        var mapperConfiguration = new MapperConfiguration(
            configuration => configuration.AddProfile<SavingsMappingProfile>(),
            NullLoggerFactory.Instance);

        _service = new SavingsService(
            _db,
            [_provider],
            currentUser,
            NullLogger<SavingsService>.Instance,
            mapperConfiguration.CreateMapper());
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task CreateGoalAsync_NormalizesSelectedMonthsToCalendarBoundaries()
    {
        var currentYear = DateTime.UtcNow.Year;
        var startMonth = DateTime.UtcNow.Month;
        var dueMonth = Math.Min(startMonth + 1, 12);

        var result = await _service.CreateGoalAsync(
            new CreateSavingsGoalRequest(
                AccountNumber,
                "Emergency reserve",
                10_000m,
                new DateTime(currentYear, startMonth, 17),
                new DateTime(currentYear, dueMonth, 4)));

        var storedGoal = await _db.Goals.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(result.StartDate, Is.EqualTo(new DateTime(currentYear, startMonth, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(result.TargetDate, Is.EqualTo(new DateTime(
                currentYear,
                dueMonth,
                DateTime.DaysInMonth(currentYear, dueMonth),
                0,
                0,
                0,
                DateTimeKind.Utc)));
            Assert.That(storedGoal.StartDate, Is.EqualTo(result.StartDate));
            Assert.That(storedGoal.TargetDate, Is.EqualTo(result.TargetDate));
        });
    }

    [Test]
    public void CreateGoalAsync_WhenPeriodIsOutsideCurrentYear_ThrowsWithoutPersisting()
    {
        var currentYear = DateTime.UtcNow.Year;

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateGoalAsync(
                new CreateSavingsGoalRequest(
                    AccountNumber,
                    "Next year reserve",
                    10_000m,
                    new DateTime(currentYear + 1, 1, 1),
                    new DateTime(currentYear + 1, 3, 31))));

        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Is.EqualTo("Savings goal start and due months must be in the current year."));
            Assert.That(_db.Goals.Count(), Is.EqualTo(0));
        });
    }

    [Test]
    public async Task CreateGoalAsync_AllowsAdjacentPeriodsAndRejectsOverlappingActivePeriod()
    {
        var currentYear = DateTime.UtcNow.Year;
        var currentMonth = DateTime.UtcNow.Month;
        if (currentMonth == 12)
        {
            Assert.Ignore("There is no later month in the current year for an adjacent-period assertion.");
        }

        var firstGoal = await _service.CreateGoalAsync(
            new CreateSavingsGoalRequest(
                AccountNumber,
                "Current month reserve",
                1_000m,
                new DateTime(currentYear, currentMonth, 1),
                new DateTime(currentYear, currentMonth, 28)));
        var secondGoal = await _service.CreateGoalAsync(
            new CreateSavingsGoalRequest(
                AccountNumber,
                "Future reserve",
                2_000m,
                new DateTime(currentYear, currentMonth + 1, 6),
                new DateTime(currentYear, 12, 12)));

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateGoalAsync(
                new CreateSavingsGoalRequest(
                    AccountNumber,
                    "Overlapping reserve",
                    3_000m,
                    new DateTime(currentYear, currentMonth + 1, 1),
                    new DateTime(currentYear, 12, 31))));

        Assert.Multiple(() =>
        {
            Assert.That(firstGoal.Id, Is.Not.EqualTo(secondGoal.Id));
            Assert.That(exception!.Message, Is.EqualTo("Savings goal period overlaps an existing active goal for this account. Choose a different start or due month."));
            Assert.That(_db.Goals.Count(), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task UpdateGoalAsync_UpdatesEditableDetailsAndNormalizesPeriod()
    {
        var currentYear = DateTime.UtcNow.Year;
        var currentMonth = DateTime.UtcNow.Month;
        var updatedDueMonth = Math.Max(currentMonth, 11);
        var goal = await _service.CreateGoalAsync(
            new CreateSavingsGoalRequest(
                AccountNumber,
                "Original reserve",
                1_000m,
                new DateTime(currentYear, currentMonth, 1),
                new DateTime(currentYear, 12, 31)));

        var updated = await _service.UpdateGoalAsync(
            goal.Id,
            new UpdateSavingsGoalRequest(
                "Updated reserve",
                2_000m,
                new DateTime(currentYear, currentMonth, 19),
                new DateTime(currentYear, updatedDueMonth, 3)));

        var storedGoal = await _db.Goals.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(updated.Name, Is.EqualTo("Updated reserve"));
            Assert.That(updated.TargetAmount, Is.EqualTo(2_000m));
            Assert.That(updated.StartDate, Is.EqualTo(new DateTime(currentYear, currentMonth, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(updated.TargetDate, Is.EqualTo(new DateTime(
                currentYear,
                updatedDueMonth,
                DateTime.DaysInMonth(currentYear, updatedDueMonth),
                0,
                0,
                0,
                DateTimeKind.Utc)));
            Assert.That(storedGoal.Name, Is.EqualTo("Updated reserve"));
            Assert.That(storedGoal.TargetAmount, Is.EqualTo(2_000m));
        });
    }

    [Test]
    public async Task UpdateGoalAsync_WhenGoalIsClosed_ThrowsWithoutChangingDetails()
    {
        var currentYear = DateTime.UtcNow.Year;
        var currentMonth = DateTime.UtcNow.Month;
        var goal = new SavingsGoalEntity
        {
            Id = 41,
            UserId = CurrentUserId,
            AccountNumber = AccountNumber,
            Name = "Closed reserve",
            Status = "Met",
            TargetAmount = 1_000m,
            OpeningBalance = 10_000m,
            StartDate = new DateTime(currentYear, currentMonth, 1, 0, 0, 0, DateTimeKind.Utc),
            TargetDate = new DateTime(currentYear, 12, 31, 0, 0, 0, DateTimeKind.Utc),
            CreatedAtUtc = DateTime.UtcNow,
            CompletedAtUtc = DateTime.UtcNow
        };
        _db.Goals.Add(goal);
        await _db.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateGoalAsync(
                goal.Id,
                new UpdateSavingsGoalRequest(
                    "Changed reserve",
                    2_000m,
                    new DateTime(currentYear, currentMonth, 1),
                    new DateTime(currentYear, 12, 31))));

        var storedGoal = await _db.Goals.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Is.EqualTo("Only an in-progress savings goal can be edited."));
            Assert.That(storedGoal.Name, Is.EqualTo("Closed reserve"));
            Assert.That(storedGoal.TargetAmount, Is.EqualTo(1_000m));
        });
    }

    [Test]
    public async Task CreateTargetAsync_AttachesTargetToRequestedGoal()
    {
        var currentYear = DateTime.UtcNow.Year;
        var currentMonth = DateTime.UtcNow.Month;
        if (currentMonth == 12)
        {
            Assert.Ignore("There is no later month in the current year for a second active goal.");
        }

        await _service.CreateGoalAsync(
            new CreateSavingsGoalRequest(
                AccountNumber,
                "Current month reserve",
                1_000m,
                new DateTime(currentYear, currentMonth, 1),
                new DateTime(currentYear, currentMonth, 28)));
        var selectedGoal = await _service.CreateGoalAsync(
            new CreateSavingsGoalRequest(
                AccountNumber,
                "Future reserve",
                2_000m,
                new DateTime(currentYear, currentMonth + 1, 1),
                new DateTime(currentYear, 12, 31)));

        var target = await _service.CreateTargetAsync(
            new CreateSavingsTargetRequest(
                AccountNumber,
                selectedGoal.Id,
                "Future target",
                500m,
                new DateTime(currentYear, currentMonth + 1, 1)),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(target.GoalId, Is.EqualTo(selectedGoal.Id));
            Assert.That(_db.Targets.Single().GoalId, Is.EqualTo(selectedGoal.Id));
        });
    }

    private static ZInAccount CreateSavingsAccount()
    {
        return new ZInAccount(
            FinancialProviders.DiscoveryKey,
            AccountNumber,
            "Savings",
            ZInAccountKind.Savings,
            "Rainy day",
            10_000m,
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
    }
}
