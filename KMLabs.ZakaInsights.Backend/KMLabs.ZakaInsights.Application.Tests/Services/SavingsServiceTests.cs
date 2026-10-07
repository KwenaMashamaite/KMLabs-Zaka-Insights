using AutoMapper;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Savings.Context;
using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Savings;
using KMLabs.ZakaInsights.Domain.Providers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SavingsAllocationCommitEntity = KMLabs.ZakaInsights.DataAccess.Savings.Entities.SavingsAllocationCommit;
using SavingsAllocationEntity = KMLabs.ZakaInsights.DataAccess.Savings.Entities.SavingsAllocation;
using SavingsGoalEntity = KMLabs.ZakaInsights.DataAccess.Savings.Entities.SavingsGoal;
using SavingsTargetEntity = KMLabs.ZakaInsights.DataAccess.Savings.Entities.SavingsTarget;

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
    public async Task GetAccountMovementsAsync_WithCreditsDebitsAndFees_ReturnsCompleteBalanceHistory()
    {
        _provider.QueryTransactionsAsync(
                Arg.Any<ZInTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns(new ZInTransactionQueryResult(
            [
                CreateTransaction(1, new DateTime(2026, 5, 3), 500m, null, null, 10_500m),
                CreateTransaction(2, new DateTime(2026, 6, 4), null, 200m, 5m, 10_295m),
                CreateTransaction(3, new DateTime(2026, 6, 4), null, 50m, null, 10_245m) with
                {
                    Fee = 3m,
                    IsSplitParent = true
                },
                CreateTransaction(4, new DateTime(2026, 6, 4), null, 50m, null, null) with
                {
                    ParentTransactionId = 3
                }
            ],
            []));

        var movements = await _service.GetAccountMovementsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(movements, Has.Count.EqualTo(4));
            Assert.That(movements[0].AccountNumber, Is.EqualTo(AccountNumber));
            Assert.That(movements[0].AccountName, Is.EqualTo("Rainy day"));
            Assert.That(movements[0].MoneyIn, Is.EqualTo(500m));
            Assert.That(movements[0].NetAmount, Is.EqualTo(500m));
            Assert.That(movements[0].Balance, Is.EqualTo(10_500m));
            Assert.That(movements[1].MoneyOut, Is.EqualTo(200m));
            Assert.That(movements[1].Fee, Is.EqualTo(5m));
            Assert.That(movements[1].NetAmount, Is.EqualTo(-205m));
            Assert.That(movements[1].Balance, Is.EqualTo(10_295m));
            Assert.That(movements[2].MoneyOut, Is.Null);
            Assert.That(movements[2].Fee, Is.EqualTo(3m));
            Assert.That(movements[2].NetAmount, Is.EqualTo(-3m));
            Assert.That(movements[3].MoneyOut, Is.EqualTo(50m));
            Assert.That(movements[3].Fee, Is.Null);
        });
        await _provider.Received(1).QueryTransactionsAsync(
            Arg.Is<ZInTransactionFilter>(filter =>
                filter.Flow == null &&
                filter.AccountNumbers != null &&
                filter.AccountNumbers.SequenceEqual(new[] { AccountNumber }) &&
                filter.Sort.SortBy == ZInTransactionSortBy.Date &&
                filter.Sort.Direction == TransactionSortDirection.Ascending),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetGoalsAsOfAsync_UsesAllocationsThroughRequestedDate()
    {
        var goal = new SavingsGoalEntity
        {
            UserId = CurrentUserId,
            AccountNumber = AccountNumber,
            Name = "Emergency reserve",
            Status = "In progress",
            TargetAmount = 1_000m,
            OpeningBalance = 10_000m,
            StartDate = new DateTime(2025, 1, 1),
            TargetDate = new DateTime(2025, 12, 31),
            CreatedAtUtc = new DateTime(2025, 1, 1)
        };
        var target = new SavingsTargetEntity
        {
            Goal = goal,
            UserId = CurrentUserId,
            AccountNumber = AccountNumber,
            Name = "Emergency reserve target",
            TargetAmount = 1_000m,
            TargetDate = new DateTime(2025, 12, 31),
            CreatedAtUtc = new DateTime(2025, 1, 1)
        };
        var beforeCommit = new SavingsAllocationCommitEntity
        {
            Goal = goal,
            UserId = CurrentUserId,
            AccountNumber = AccountNumber,
            Amount = 250m,
            CommittedBalance = 10_250m,
            CreatedAtUtc = new DateTime(2025, 7, 15)
        };
        var afterCommit = new SavingsAllocationCommitEntity
        {
            Goal = goal,
            UserId = CurrentUserId,
            AccountNumber = AccountNumber,
            Amount = 300m,
            CommittedBalance = 10_550m,
            CreatedAtUtc = new DateTime(2025, 8, 1)
        };
        var beforeAllocation = new SavingsAllocationEntity
        {
            Commit = beforeCommit,
            Target = target,
            UserId = CurrentUserId,
            Amount = 250m,
            CreatedAtUtc = beforeCommit.CreatedAtUtc
        };
        var afterAllocation = new SavingsAllocationEntity
        {
            Commit = afterCommit,
            Target = target,
            UserId = CurrentUserId,
            Amount = 300m,
            CreatedAtUtc = afterCommit.CreatedAtUtc
        };
        target.Allocations.Add(beforeAllocation);
        target.Allocations.Add(afterAllocation);
        goal.Targets.Add(target);
        goal.AllocationCommits.Add(beforeCommit);
        goal.AllocationCommits.Add(afterCommit);
        _db.Goals.Add(goal);
        await _db.SaveChangesAsync();

        var result = await _service.GetGoalsAsOfAsync(new DateTime(2025, 7, 31));

        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].SavedAmount, Is.EqualTo(250m));
            Assert.That(result[0].Targets, Has.Count.EqualTo(1));
            Assert.That(result[0].Targets[0].SavedAmount, Is.EqualTo(250m));
        });
    }

    [Test]
    public async Task CreateGoalAsync_NormalizesSelectedMonthsToCalendarBoundaries()
    {
        var currentYear = DateTime.UtcNow.Year;
        var startMonth = GetFutureStartMonth();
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
    public void CreateGoalAsync_WhenStartMonthIsInThePast_ThrowsWithoutPersisting()
    {
        var today = DateTime.UtcNow.Date;
        if (today.Month == 1)
        {
            Assert.Ignore("There is no past month in the current year during January.");
        }

        var currentYear = today.Year;
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateGoalAsync(
                new CreateSavingsGoalRequest(
                    AccountNumber,
                    "Past reserve",
                    10_000m,
                    new DateTime(currentYear, today.Month - 1, 17),
                    new DateTime(currentYear, today.Month, 4))));

        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Is.EqualTo("Savings goal start month cannot be in the past."));
            Assert.That(_db.Goals.Count(), Is.EqualTo(0));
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
        var startMonth = GetFutureStartMonth();
        if (startMonth >= 11)
        {
            Assert.Ignore("There is no later month in the current year for an adjacent-period assertion.");
        }

        var firstGoal = await _service.CreateGoalAsync(
            new CreateSavingsGoalRequest(
                AccountNumber,
                "Current month reserve",
                1_000m,
                new DateTime(currentYear, startMonth, 1),
                new DateTime(currentYear, startMonth, 28)));
        var secondGoal = await _service.CreateGoalAsync(
            new CreateSavingsGoalRequest(
                AccountNumber,
                "Future reserve",
                2_000m,
                new DateTime(currentYear, startMonth + 1, 6),
                new DateTime(currentYear, 12, 12)));

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateGoalAsync(
                new CreateSavingsGoalRequest(
                    AccountNumber,
                    "Overlapping reserve",
                    3_000m,
                    new DateTime(currentYear, startMonth + 1, 1),
                    new DateTime(currentYear, 12, 31))));

        Assert.Multiple(() =>
        {
            Assert.That(firstGoal.Id, Is.Not.EqualTo(secondGoal.Id));
            Assert.That(exception!.Message, Is.EqualTo("Savings goal period overlaps existing active goal \"Future reserve\" for this account. Choose a different start or due month."));
            Assert.That(_db.Goals.Count(), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task UpdateGoalAsync_UpdatesEditableDetailsAndNormalizesPeriod()
    {
        var currentYear = DateTime.UtcNow.Year;
        var startMonth = GetFutureStartMonth();
        var updatedDueMonth = Math.Max(startMonth, 11);
        var goal = await _service.CreateGoalAsync(
            new CreateSavingsGoalRequest(
                AccountNumber,
                "Original reserve",
                1_000m,
                new DateTime(currentYear, startMonth, 1),
                new DateTime(currentYear, 12, 31)));

        var updated = await _service.UpdateGoalAsync(
            goal.Id,
            new UpdateSavingsGoalRequest(
                "Updated reserve",
                2_000m,
                new DateTime(currentYear, startMonth, 19),
                new DateTime(currentYear, updatedDueMonth, 3)));

        var storedGoal = await _db.Goals.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(updated.Name, Is.EqualTo("Updated reserve"));
            Assert.That(updated.TargetAmount, Is.EqualTo(2_000m));
            Assert.That(updated.StartDate, Is.EqualTo(new DateTime(currentYear, startMonth, 1, 0, 0, 0, DateTimeKind.Utc)));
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
        var startMonth = GetFutureStartMonth();
        if (startMonth >= 11)
        {
            Assert.Ignore("There is no later month in the current year for a second active goal.");
        }

        await _service.CreateGoalAsync(
            new CreateSavingsGoalRequest(
                AccountNumber,
                "Current month reserve",
                1_000m,
                new DateTime(currentYear, startMonth, 1),
                new DateTime(currentYear, startMonth, 28)));
        var selectedGoal = await _service.CreateGoalAsync(
            new CreateSavingsGoalRequest(
                AccountNumber,
                "Future reserve",
                2_000m,
                new DateTime(currentYear, startMonth + 1, 1),
                new DateTime(currentYear, 12, 31)));

        var target = await _service.CreateTargetAsync(
            new CreateSavingsTargetRequest(
                AccountNumber,
                selectedGoal.Id,
                "Future target",
                500m,
                new DateTime(currentYear, startMonth + 1, 1)),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(target.GoalId, Is.EqualTo(selectedGoal.Id));
            Assert.That(_db.Targets.Single().GoalId, Is.EqualTo(selectedGoal.Id));
        });
    }

    [Test]
    public async Task CreateTargetAsync_WhenDuplicateIsRequested_CreatesTargetsForRemainingMonths()
    {
        var currentYear = DateTime.UtcNow.Year;
        var startMonth = GetFutureStartMonth();
        if (startMonth >= 11)
        {
            Assert.Ignore("There is not enough room in the current year to distinguish the selected month from the goal start month.");
        }

        var goal = await _service.CreateGoalAsync(
            new CreateSavingsGoalRequest(
                AccountNumber,
                "Monthly reserve",
                2_000m,
                new DateTime(currentYear, startMonth, 1),
                new DateTime(currentYear, 12, 31)));

        var firstTarget = await _service.CreateTargetAsync(
            new CreateSavingsTargetRequest(
                AccountNumber,
                goal.Id,
                "Monthly contribution",
                100m,
                new DateTime(currentYear, startMonth + 1, 14),
                true));

        var targets = await _db.Targets
            .OrderBy(target => target.TargetDate)
            .ToListAsync();

        Assert.Multiple(() =>
        {
            Assert.That(firstTarget.TargetDate, Is.EqualTo(new DateTime(
                currentYear,
                startMonth,
                DateTime.DaysInMonth(currentYear, startMonth),
                0,
                0,
                0,
                DateTimeKind.Utc)));
            Assert.That(targets, Has.Count.EqualTo(13 - startMonth));
            Assert.That(targets.Select(target => target.TargetDate.Month), Is.EqualTo(
                Enumerable.Range(startMonth, 13 - startMonth)));
            Assert.That(targets.All(target => target.GoalId == goal.Id), Is.True);
        });
    }

    [Test]
    public async Task CreateTargetAsync_WhenTargetMonthOverlapsExistingTarget_ThrowsWithoutAddingTarget()
    {
        var currentYear = DateTime.UtcNow.Year;
        var startMonth = GetFutureStartMonth();
        var goal = await _service.CreateGoalAsync(
            new CreateSavingsGoalRequest(
                AccountNumber,
                "Target reserve",
                2_000m,
                new DateTime(currentYear, startMonth, 1),
                new DateTime(currentYear, 12, 31)));

        await _service.CreateTargetAsync(
            new CreateSavingsTargetRequest(
                AccountNumber,
                goal.Id,
                "First target",
                100m,
                new DateTime(currentYear, startMonth, 1)));

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateTargetAsync(
                new CreateSavingsTargetRequest(
                    AccountNumber,
                    goal.Id,
                    "Duplicate target",
                    100m,
                    new DateTime(currentYear, startMonth, 27))));

        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Is.EqualTo("Savings target period overlaps an existing target. Choose a different target month."));
            Assert.That(_db.Targets.Count(), Is.EqualTo(1));
        });
    }

    private static int GetFutureStartMonth()
    {
        var today = DateTime.UtcNow.Date;
        if (today.Month == 12 && today.Day > 1)
        {
            Assert.Ignore("There is no future start month left in the current year.");
        }

        return today.Day == 1 ? today.Month : today.Month + 1;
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

    private static ZInTransaction CreateTransaction(
        int id,
        DateTime date,
        decimal? moneyIn,
        decimal? moneyOut,
        decimal? fee,
        decimal? balance)
    {
        return new ZInTransaction(
            FinancialProviders.DiscoveryKey,
            id,
            AccountNumber,
            date,
            "Savings movement",
            "Savings movement",
            null,
            "Transfer",
            "Transfer",
            null,
            moneyIn,
            moneyOut,
            fee,
            balance,
            null,
            "Statement");
    }
}
