using System.Data.Common;
using System.Diagnostics;
using AutoMapper;
using KMLabs.Queueing.Interfaces;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Models.Budgets;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Budgets.Context;
using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Banking.Discovery;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Rules;
using KMLabs.ZakaInsights.DTOs.Salary;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using BudgetEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.Budget;
using BudgetItemEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetItem;
using BudgetComponentEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetComponent;
using BudgetRuleEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetRule;
using EntityDescriptionMatchType = KMLabs.ZakaInsights.DataAccess.Rules.DescriptionMatchType;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class BudgetServiceTests
{
    private const string CurrentUserId = "current-user";
    private const int PayDay = 27;

    private SqliteConnection _budgetConnection = null!;
    private SqliteConnection _categorizationConnection = null!;
    private BudgetsDbContext _budgetsDb = null!;
    private CategorizationDbContext _categorizationDb = null!;
    private ICapitecBankService _capitecBankService = null!;
    private IDiscoveryBankService _discoveryBankService = null!;
    private ITransactionCategorizationService _categorizationService = null!;
    private ISalaryService _salaryService = null!;
    private IBudgetPeriodNotificationService _notificationService = null!;
    private IMessageQueuePublisher _queuePublisher = null!;
    private ITransferRuleService _transferRuleService = null!;
    private BudgetService _service = null!;
    private readonly BudgetCommandCounter _commandCounter = new();

    [SetUp]
    public async Task SetUp()
    {
        _budgetConnection = new SqliteConnection("Data Source=:memory:");
        _categorizationConnection = new SqliteConnection("Data Source=:memory:");
        await _budgetConnection.OpenAsync();
        await _categorizationConnection.OpenAsync();

        var encryptor = new TestDataEncryptor();
        _budgetsDb = new BudgetsDbContext(
            new DbContextOptionsBuilder<BudgetsDbContext>()
                .UseSqlite(_budgetConnection)
                .AddInterceptors(_commandCounter)
                .Options,
            encryptor);
        _categorizationDb = new CategorizationDbContext(
            new DbContextOptionsBuilder<CategorizationDbContext>()
                .UseSqlite(_categorizationConnection)
                .Options);
        await _budgetsDb.Database.EnsureCreatedAsync();
        await _categorizationDb.Database.EnsureCreatedAsync();

        _capitecBankService = Substitute.For<ICapitecBankService>();
        _discoveryBankService = Substitute.For<IDiscoveryBankService>();
        _categorizationService = Substitute.For<ITransactionCategorizationService>();
        _salaryService = Substitute.For<ISalaryService>();
        _notificationService = Substitute.For<IBudgetPeriodNotificationService>();
        _queuePublisher = Substitute.For<IMessageQueuePublisher>();
        _transferRuleService = Substitute.For<ITransferRuleService>();
        _transferRuleService.GetAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<ZInTransferRule>());

        _capitecBankService
            .GetTransactionsAsync(Arg.Any<CapitecBankTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<CapitecBankTransaction>());
        _discoveryBankService
            .GetTransactionsAsync(Arg.Any<DiscoveryBankTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<DiscoveryBankTransaction>());
        _capitecBankService.GetTransactionCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<string>());
        _discoveryBankService.GetTransactionCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<string>());

        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(CurrentUserId);
        var mapperConfiguration = new MapperConfiguration(
            configuration =>
            {
                configuration.AddProfile<BudgetMappingProfile>();
                configuration.AddProfile<FinancialMappingProfile>();
            },
            NullLoggerFactory.Instance);

        _service = new BudgetService(
            _budgetsDb,
            _categorizationDb,
            _capitecBankService,
            _discoveryBankService,
            _categorizationService,
            _salaryService,
            Substitute.For<IUserSettingsService>(),
            _transferRuleService,
            _notificationService,
            _queuePublisher,
            Microsoft.Extensions.Options.Options.Create(
                new BudgetFinalizationQueueOptions { QueueName = "budget-finalization" }),
            currentUser,
            NullLogger<BudgetService>.Instance,
            mapperConfiguration.CreateMapper());
    }

    [TearDown]
    public async Task TearDown()
    {
        await _budgetsDb.DisposeAsync();
        await _categorizationDb.DisposeAsync();
        await _budgetConnection.DisposeAsync();
        await _categorizationConnection.DisposeAsync();
    }

    [Test]
    public async Task GetBudgetPeriodProposalAsync_NormalizesMonthAndUsesPreviousPayslipNettPay()
    {
        var requestedMonth = new DateTime(2026, 7, 26);
        _salaryService.GetPaySlipAsync(
                new DateTime(2026, 6, 1),
                Arg.Any<CancellationToken>())
            .Returns(CreatePaySlip(new DateTime(2026, 6, 1), 25_000m));

        var result = await _service.GetBudgetPeriodProposalAsync(requestedMonth);

        Assert.Multiple(() =>
        {
            Assert.That(result.BudgetMonth, Is.EqualTo(new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(result.SalaryIncome, Is.EqualTo(25_000m));
        });
    }

    [Test]
    public async Task GetBudgetPeriodProposalAsync_WhenPayslipIsMissing_ReturnsNoSuggestedAmount()
    {
        _salaryService.GetPaySlipAsync(Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((PaySlip?)null);

        var proposal = await _service.GetBudgetPeriodProposalAsync(new DateTime(2026, 7, 26));

        Assert.Multiple(() =>
        {
            Assert.That(proposal.BudgetMonth, Is.EqualTo(new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(proposal.SalaryIncome, Is.Zero);
        });
    }

    [TestCase(0, PayDay, "Budget amount must be greater than zero.")]
    [TestCase(-1, PayDay, "Budget amount must be greater than zero.")]
    [TestCase(1000, 0, "Pay day must be a valid day of the month.")]
    [TestCase(1000, 32, "Pay day must be a valid day of the month.")]
    public void CreateBudgetAsync_WithInvalidAmountOrPayDay_Throws(
        decimal amount,
        int payDay,
        string expectedMessage)
    {
        var month = new DateTime(2026, 7, 1);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetAsync(
                new CreateBudgetRequest(amount, payDay, month, month, true)));

        Assert.That(exception!.Message, Is.EqualTo(expectedMessage));
    }

    [Test]
    public void CreateBudgetAsync_WhenStartMonthIsAfterEndMonth_Throws()
    {
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetAsync(
                new CreateBudgetRequest(
                    1000m,
                    PayDay,
                    new DateTime(2026, 8, 1),
                    new DateTime(2026, 7, 1),
                    true)));

        Assert.That(exception!.Message, Is.EqualTo("Budget start month cannot be after the end month."));
    }

    [Test]
    public void CreateBudgetAsync_WithMultipleMonths_Throws()
    {
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetAsync(
                new CreateBudgetRequest(
                    1000m,
                    PayDay,
                    new DateTime(2026, 7, 1),
                    new DateTime(2026, 8, 1),
                    true)));

        Assert.That(exception!.Message, Is.EqualTo("Create one budget period at a time."));
    }

    [Test]
    public void CreateBudgetAsync_WhenNotConfirmed_ThrowsWithoutRequiringPayslip()
    {
        var month = new DateTime(2026, 7, 1);
        _salaryService.GetPaySlipAsync(Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((PaySlip?)null);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetAsync(
                new CreateBudgetRequest(1000m, PayDay, month, month, false)));

        Assert.That(exception!.Message, Is.EqualTo("Confirm the budget before saving it."));
    }

    [Test]
    public async Task CreateBudgetAsync_WhenMonthAlreadyExists_ThrowsWithoutAddingBudget()
    {
        var month = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc);
        _budgetsDb.Budgets.Add(CreateBudgetEntity(1, CurrentUserId, month));
        await _budgetsDb.SaveChangesAsync();
        _salaryService.GetPaySlipAsync(Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((PaySlip?)null);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetAsync(
                new CreateBudgetRequest(1000m, PayDay, month, month, true)));

        Assert.Multiple(() =>
        {
            Assert.That(
                exception!.Message,
                Is.EqualTo(
                    "A budget is already set for one or more selected months. Edit the existing budget instead."));
            Assert.That(_budgetsDb.Budgets.Count(), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task CreateBudgetAsync_PersistsConfirmedManualAmountWithoutPayslipForCurrentUser()
    {
        var month = GetActiveSalaryMonth(PayDay);
        _salaryService.GetPaySlipAsync(Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((PaySlip?)null);

        var result = await _service.CreateBudgetAsync(
            new CreateBudgetRequest(4_000m, PayDay, month, month, true));

        var entity = await _budgetsDb.Budgets.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(entity.UserId, Is.EqualTo(CurrentUserId));
            Assert.That(entity.IsCommitted, Is.True);
            Assert.That(entity.Amount, Is.EqualTo(4_000m));
            Assert.That(result.Single().Amount, Is.EqualTo(4_000m));
            Assert.That(
                _budgetsDb.BudgetItems.Count(item => item.IsSystemGenerated),
                Is.EqualTo(2));
        });
        await _notificationService.Received(1).NotifyBudgetPeriodsCreatedAsync(
            Arg.Is<IReadOnlyList<CreatedBudgetPeriod>>(periods => periods.Count == 1),
            Arg.Any<CancellationToken>());
    }

    [TestCase(1, true)]
    [TestCase(2, false)]
    public async Task CreateBudgetAsync_WhenPeriodHasEnded_CopiesOnlyImmediatelyPreviousRecurringItems(
        int monthsBetweenBudgets,
        bool shouldCarryOver)
    {
        var month = GetActiveSalaryMonth(PayDay).AddMonths(-1);
        var sourceMonth = month.AddMonths(-monthsBetweenBudgets);
        var source = CreateBudgetEntity(1, CurrentUserId, sourceMonth);
        var food = CreateBudgetItemEntity(1, CurrentUserId, source, sourceMonth);
        food.IsRecurring = true;
        food.Rules.Add(new BudgetRuleEntity
        {
            UserId = CurrentUserId,
            Provider = "Capitec",
            Category = "Groceries",
            DescriptionValue = "Supermarket",
            DescriptionMatchType = EntityDescriptionMatchType.Equals
        });
        var other = CreateBudgetItemEntity(2, CurrentUserId, source, sourceMonth);
        other.Name = "Other recurring";
        other.IsRecurring = true;
        food.Components.Add(new BudgetComponentEntity
        {
            UserId = CurrentUserId,
            ChildBudgetItemId = other.Id,
            ChildBudgetItem = other,
            IsExcluded = true
        });
        source.BudgetItems.Add(food);
        source.BudgetItems.Add(other);
        var nonRecurring = CreateBudgetItemEntity(3, CurrentUserId, source, sourceMonth);
        nonRecurring.Name = "One-time expense";
        source.BudgetItems.Add(nonRecurring);
        _budgetsDb.Budgets.Add(source);
        await _budgetsDb.SaveChangesAsync();

        var proposal = await _service.GetBudgetPeriodProposalAsync(month);
        await _service.CreateBudgetAsync(new CreateBudgetRequest(4_000m, PayDay, month, month, true));
        var items = await _budgetsDb.BudgetItems.AsNoTracking()
            .Include(item => item.Rules)
            .Include(item => item.Components)
            .Where(item => item.BudgetMonth == month)
            .ToListAsync();
        var copied = items.Where(item => !item.IsSystemGenerated).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(proposal.HasRecurringBudgetGap, Is.EqualTo(!shouldCarryOver));
            Assert.That(items.Count(item => item.IsSystemGenerated), Is.EqualTo(2));
            Assert.That(copied.Count, Is.EqualTo(shouldCarryOver ? 2 : 0));
        });
        if (shouldCarryOver)
        {
            var carriedFood = copied.Single(item => item.Name == food.Name);
            var carriedOther = copied.Single(item => item.Name == other.Name);
            Assert.Multiple(() =>
            {
                Assert.That(carriedFood.IsRecurring, Is.True);
                Assert.That(carriedFood.Rules.Single().DescriptionValue, Is.EqualTo("Supermarket"));
                Assert.That(carriedFood.Components.Single().ChildBudgetItemId, Is.EqualTo(carriedOther.Id));
                Assert.That(carriedFood.Components.Single().IsExcluded, Is.True);
            });
        }
    }

    [Test]
    public async Task CreateBudgetAsync_WhenRecurringItemsExceedAmount_RejectsWithoutSavingPeriod()
    {
        var month = GetActiveSalaryMonth(PayDay).AddMonths(-1);
        var source = CreateBudgetEntity(1, CurrentUserId, month.AddMonths(-1));
        var recurring = CreateBudgetItemEntity(1, CurrentUserId, source, source.FromMonth);
        recurring.Amount = 150m;
        recurring.IsRecurring = true;
        _budgetsDb.AddRange(source, recurring);
        await _budgetsDb.SaveChangesAsync();

        var proposal = await _service.GetBudgetPeriodProposalAsync(month);
        Assert.That(proposal.RecurringItems!.Single().Id, Is.EqualTo(recurring.Id));
        var error = Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.CreateBudgetAsync(new CreateBudgetRequest(100m, PayDay, month, month, true)));

        Assert.That(error!.Message, Does.Contain("recurring items exceed"));
        Assert.That(await _budgetsDb.Budgets.AsNoTracking().AnyAsync(item => item.FromMonth == month), Is.False);
        Assert.That(await _budgetsDb.BudgetItems.AsNoTracking().AnyAsync(item => item.BudgetMonth == month), Is.False);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task CreateBudgetAsync_WhenRecurringSelectionIsProvided_CopiesOnlySelectedAdjustedItems(bool futurePeriod)
    {
        var month = GetActiveSalaryMonth(PayDay).AddMonths(futurePeriod ? 2 : -1);
        var source = CreateBudgetEntity(1, CurrentUserId, month.AddMonths(-1));
        var first = CreateBudgetItemEntity(1, CurrentUserId, source, source.FromMonth);
        first.Amount = 220m;
        first.IsRecurring = true;
        var second = CreateBudgetItemEntity(2, CurrentUserId, source, source.FromMonth);
        second.Name = "Transport";
        second.Amount = 140m;
        second.IsRecurring = true;
        _budgetsDb.AddRange(source, first, second);
        await _budgetsDb.SaveChangesAsync();

        await _service.CreateBudgetAsync(new CreateBudgetRequest(100m, PayDay, month, month, true,
            [new RecurringBudgetItemSelection(first.Id, 90m)]));

        var items = await _budgetsDb.BudgetItems.AsNoTracking().Where(item => item.BudgetMonth == month).ToListAsync();
        Assert.That(items.Count(item => item.IsSystemGenerated), Is.EqualTo(futurePeriod ? 0 : 2));
        Assert.That(items.Single(item => !item.IsSystemGenerated).Name, Is.EqualTo(first.Name));
        Assert.That(items.Single(item => !item.IsSystemGenerated).Amount, Is.EqualTo(90m));
    }

    [Test]
    public async Task CreateBudgetAsync_WhenRecurringSelectionIsEmpty_DoesNotCopyAtPeriodStart()
    {
        var month = GetActiveSalaryMonth(PayDay);
        var source = CreateBudgetEntity(1, CurrentUserId, month.AddMonths(-1));
        var item = CreateBudgetItemEntity(1, CurrentUserId, source, source.FromMonth);
        item.IsRecurring = true;
        _budgetsDb.AddRange(source, item);
        await _budgetsDb.SaveChangesAsync();

        await _service.CreateBudgetAsync(new CreateBudgetRequest(100m, PayDay, month, month, true, []));
        await _service.CreateStartedBudgetPeriodsAsync();
        Assert.That(await _budgetsDb.BudgetItems.AsNoTracking()
            .AnyAsync(candidate => candidate.BudgetMonth == month && !candidate.IsSystemGenerated), Is.False);
    }

    [Test]
    public async Task CreateBudgetAsync_WhenFuturePeriodHasNotStarted_LeavesInitializationScheduled()
    {
        var month = GetActiveSalaryMonth(PayDay).AddMonths(2);
        var proposal = await _service.GetBudgetPeriodProposalAsync(month);
        await _service.CreateBudgetAsync(new CreateBudgetRequest(4_000m, PayDay, month, month, true));

        Assert.That(proposal.HasRecurringBudgetGap, Is.False);
        Assert.That(await _budgetsDb.BudgetItems.AnyAsync(), Is.False);
    }

    [Test]
    public async Task DeleteBudgetAsync_RemovesOwnedPeriodAndItsItemsButNotOtherPeriods()
    {
        var month = GetActiveSalaryMonth(PayDay).AddMonths(-1);
        var period = CreateBudgetEntity(1, CurrentUserId, month);
        var laterPeriod = CreateBudgetEntity(2, CurrentUserId, month.AddMonths(1));
        var otherUserPeriod = CreateBudgetEntity(3, "another-user", month);
        var parent = CreateBudgetItemEntity(1, CurrentUserId, period, month);
        var child = CreateBudgetItemEntity(2, CurrentUserId, period, month);
        child.Rules.Add(new BudgetRuleEntity { UserId = CurrentUserId, Provider = "Capitec", Category = "Food" });
        parent.Components.Add(new BudgetComponentEntity
        {
            UserId = CurrentUserId,
            ChildBudgetItem = child,
            ChildBudgetItemId = child.Id
        });
        _budgetsDb.AddRange(period, laterPeriod, otherUserPeriod, parent, child,
            CreateBudgetItemEntity(3, CurrentUserId, laterPeriod, laterPeriod.FromMonth));
        await _budgetsDb.SaveChangesAsync();

        await _service.DeleteBudgetAsync(otherUserPeriod.Id);
        await _service.DeleteBudgetAsync(period.Id);
        await _service.DeleteBudgetAsync(period.Id);

        Assert.That(await _budgetsDb.Budgets.OrderBy(budget => budget.Id).Select(budget => budget.Id).ToArrayAsync(),
            Is.EqualTo(new[] { 2, 3 }));
        Assert.That(await _budgetsDb.BudgetItems.Select(item => item.Id).ToArrayAsync(), Is.EqualTo(new[] { 3 }));
        Assert.That(await _budgetsDb.BudgetComponents.AnyAsync(), Is.False);
        Assert.That(await _budgetsDb.BudgetRules.AnyAsync(), Is.False);
    }

    [Test]
    public async Task DeleteBudgetAsync_WhenFinalizationChangesAtDelete_RollsBackItemDeletion()
    {
        var month = GetActiveSalaryMonth(PayDay).AddMonths(-1);
        var period = CreateBudgetEntity(1, CurrentUserId, month);
        _budgetsDb.AddRange(period, CreateBudgetItemEntity(1, CurrentUserId, period, month));
        await _budgetsDb.SaveChangesAsync();
        _commandCounter.FinalizeBeforeBudgetDelete = true;

        var failure = Assert.ThrowsAsync<InvalidOperationException>(() => _service.DeleteBudgetAsync(period.Id));

        Assert.That(_commandCounter.FinalizeBeforeBudgetDelete, Is.False);
        Assert.That(failure!.Message, Does.Contain("finalized"));
        Assert.That(await _budgetsDb.Budgets.AnyAsync(budget => budget.Id == period.Id), Is.True);
        Assert.That(await _budgetsDb.BudgetItems.AnyAsync(item => item.BudgetId == period.Id), Is.True);
    }

    [Test]
    public async Task DeleteBudgetAsync_WhenReferencedByAnotherPeriod_LeavesBothPeriodsUnchanged()
    {
        var month = GetActiveSalaryMonth(PayDay).AddMonths(-1);
        var earlier = CreateBudgetEntity(1, CurrentUserId, month);
        var later = CreateBudgetEntity(2, CurrentUserId, month.AddMonths(1));
        var child = CreateBudgetItemEntity(1, CurrentUserId, earlier, month);
        var parent = CreateBudgetItemEntity(2, CurrentUserId, later, later.FromMonth);
        parent.Components.Add(new BudgetComponentEntity
        {
            UserId = CurrentUserId,
            ChildBudgetItem = child,
            ChildBudgetItemId = child.Id
        });
        _budgetsDb.AddRange(earlier, later, parent, child);
        await _budgetsDb.SaveChangesAsync();

        var failure = Assert.ThrowsAsync<InvalidOperationException>(() => _service.DeleteBudgetAsync(earlier.Id));

        Assert.That(failure!.Message, Does.Contain("used by another budget"));
        Assert.That(await _budgetsDb.Budgets.CountAsync(), Is.EqualTo(2));
        Assert.That(await _budgetsDb.BudgetComponents.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task DeleteBudgetAsync_WhenFinalized_LeavesBudgetAndItemsUntouched()
    {
        var month = GetActiveSalaryMonth(PayDay).AddMonths(-1);
        var period = CreateBudgetEntity(1, CurrentUserId, month);
        period.IsFinalized = true;
        _budgetsDb.AddRange(period, CreateBudgetItemEntity(1, CurrentUserId, period, month));
        await _budgetsDb.SaveChangesAsync();

        var failure = Assert.ThrowsAsync<InvalidOperationException>(() => _service.DeleteBudgetAsync(period.Id));

        Assert.That(failure!.Message, Does.Contain("finalized"));
        Assert.That(await _budgetsDb.Budgets.AnyAsync(budget => budget.Id == period.Id), Is.True);
        Assert.That(await _budgetsDb.BudgetItems.AnyAsync(item => item.BudgetId == period.Id), Is.True);
    }

    [Test]
    public void UpdateBudgetAsync_WhenBudgetDoesNotExist_Throws()
    {
        var month = new DateTime(2027, 1, 1);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateBudgetAsync(
                999,
                new UpdateBudgetRequest(1000m, PayDay, month, month)));

        Assert.That(exception!.Message, Is.EqualTo("Budget not found."));
    }

    [Test]
    public async Task UpdateBudgetAsync_WhenBudgetIsFinalized_Throws()
    {
        var month = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        budget.IsFinalized = true;
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateBudgetAsync(
                1,
                new UpdateBudgetRequest(1200m, PayDay, month, month)));

        Assert.That(
            exception!.Message,
            Is.EqualTo(
                "This budget has been finalized. Its budget items can no longer be added, changed, or removed."));
    }

    [Test]
    public async Task UpdateBudgetAsync_WhenAllocationsExist_Throws()
    {
        var month = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        budget.BudgetItems.Add(CreateBudgetItemEntity(1, CurrentUserId, budget, month));
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateBudgetAsync(
                1,
                new UpdateBudgetRequest(1200m, PayDay, month, month)));

        Assert.That(
            exception!.Message,
            Is.EqualTo("This budget has already been confirmed and can no longer be changed."));
    }

    [Test]
    public async Task UpdateBudgetAsync_UpdatesUnallocatedBudget()
    {
        var month = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        _budgetsDb.Budgets.Add(CreateBudgetEntity(1, CurrentUserId, month));
        await _budgetsDb.SaveChangesAsync();

        var result = await _service.UpdateBudgetAsync(
            1,
            new UpdateBudgetRequest(1_500m, 15, month, month));

        Assert.Multiple(() =>
        {
            Assert.That(result.Single().Amount, Is.EqualTo(1_500m));
            Assert.That(result.Single().PayDay, Is.EqualTo(15));
        });
    }

    [Test]
    public void FinalizeBudgetAsync_WhenBudgetDoesNotExist_Throws()
    {
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.FinalizeBudgetAsync(999));

        Assert.That(exception!.Message, Is.EqualTo("Budget not found."));
    }

    [Test]
    public async Task FinalizeBudgetAsync_WhenPeriodIsStillOpen_Throws()
    {
        var month = GetActiveSalaryMonth(PayDay);
        _budgetsDb.Budgets.Add(CreateBudgetEntity(1, CurrentUserId, month));
        await _budgetsDb.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.FinalizeBudgetAsync(1));

        Assert.That(exception!.Message, Does.StartWith("This budget can only be finalized after the period closes on"));
    }

    [Test]
    public async Task FinalizeBudgetAsync_WhenAlreadyFinalized_IsIdempotent()
    {
        var month = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        budget.IsFinalized = true;
        budget.FinalizedAtUtc = DateTime.UtcNow.AddDays(-1);
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();

        var result = await _service.FinalizeBudgetAsync(1);

        Assert.That(result.IsFinalized, Is.True);
        await _queuePublisher.DidNotReceive().PublishAsync(
            Arg.Any<string>(),
            Arg.Any<BudgetFinalizationWorkItem>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task FinalizeBudgetAsync_ClosesBudgetAndQueuesIndependentWorkItems()
    {
        var month = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        _budgetsDb.Budgets.Add(CreateBudgetEntity(1, CurrentUserId, month));
        await _budgetsDb.SaveChangesAsync();

        var result = await _service.FinalizeBudgetAsync(1);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFinalized, Is.True);
            Assert.That(_budgetsDb.Budgets.Single().FinalizedAtUtc, Is.Not.Null);
        });
        await _queuePublisher.Received(1).PublishAsync(
            "budget-finalization",
            Arg.Is<BudgetFinalizationWorkItem>(
                item => item.BudgetId == 1 &&
                    item.UserId == CurrentUserId &&
                    item.WorkType == BudgetFinalizationWorkType.DocumentDelivery),
            CancellationToken.None);
        await _queuePublisher.Received(1).PublishAsync(
            "budget-finalization",
            Arg.Is<BudgetFinalizationWorkItem>(
                item => item.WorkType == BudgetFinalizationWorkType.Notification),
            CancellationToken.None);
    }

    [Test]
    public async Task GetRuleOptionsAsync_DeduplicatesAndSortsProviderCategories()
    {
        _capitecBankService.GetTransactionCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns(["Utilities", "food", "Food"]);
        _discoveryBankService.GetTransactionCategoriesAsync(Arg.Any<CancellationToken>())
            .Returns(["Travel", "bank fees", "Travel"]);

        var result = await _service.GetRuleOptionsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Count.EqualTo(2));
            Assert.That(result[0].Categories, Is.EqualTo(new[] { "food", "Utilities" }).IgnoreCase);
            Assert.That(result[1].Categories, Is.EqualTo(new[] { "bank fees", "Travel" }).IgnoreCase);
        });
    }

    [Test]
    public async Task GetBudgetsAsync_ReturnsOnlyCurrentUsersBudgetsNewestFirst()
    {
        _budgetsDb.Budgets.AddRange(
            CreateBudgetEntity(1, CurrentUserId, new DateTime(2025, 1, 1)),
            CreateBudgetEntity(2, CurrentUserId, new DateTime(2025, 3, 1)),
            CreateBudgetEntity(3, "another-user", new DateTime(2025, 4, 1)));
        await _budgetsDb.SaveChangesAsync();

        var result = await _service.GetBudgetsAsync();

        Assert.That(result.Select(budget => budget.Id), Is.EqualTo(new[] { 2, 1 }));
    }

    [Test]
    public async Task GetBudgetPeriodsAsync_ReturnsLightweightPeriodsNewestFirst()
    {
        var multiMonthBudget = CreateBudgetEntity(1, CurrentUserId, new DateTime(2025, 1, 1));
        multiMonthBudget.ToMonth = new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        _budgetsDb.Budgets.AddRange(
            multiMonthBudget,
            CreateBudgetEntity(2, "another-user", new DateTime(2025, 4, 1)));
        await _budgetsDb.SaveChangesAsync();

        var result = await _service.GetBudgetPeriodsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.Select(period => period.Id), Is.EqualTo(new[] { 1, 1, 1 }));
            Assert.That(
                result.Select(period => period.Month),
                Is.EqualTo(new[]
                {
                    new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc),
                    new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                    new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                }));
            Assert.That(result[0].PeriodStartDate, Is.EqualTo(new DateTime(2025, 2, 27)));
            Assert.That(result[0].PeriodEndDate, Is.EqualTo(new DateTime(2025, 3, 26)));
        });
    }

    [Test]
    public async Task ScopedBudgetReads_KeepExactMonthValuesAndDoNotReadAnUnrelatedItem()
    {
        var january = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var february = january.AddMonths(1);
        var budget = CreateBudgetEntity(1, CurrentUserId, january);
        budget.ToMonth = february;
        budget.IsFinalized = true;
        var item = CreateBudgetItemEntity(11, CurrentUserId, budget, february);
        item.Amount = 200m;
        var unrelated = CreateBudgetItemEntity(12, CurrentUserId, budget, february);
        unrelated.Rules.Add(new BudgetRuleEntity { UserId = CurrentUserId, Provider = "Capitec", Category = "Food" });
        var foreignBudget = CreateBudgetEntity(2, "another-user", february);
        var foreignItem = CreateBudgetItemEntity(21, "another-user", foreignBudget, february);
        _budgetsDb.Budgets.AddRange(budget, foreignBudget);
        _budgetsDb.BudgetItems.AddRange(item, unrelated, foreignItem);
        await _budgetsDb.SaveChangesAsync();

        var options = await _service.GetBudgetPeriodOptionsAsync();
        var scoped = await _service.GetBudgetPeriodAsync(1, february);
        var scopedItem = await _service.GetBudgetItemAsync(11, 1, february);
        var noForeignPeriod = await _service.GetBudgetPeriodAsync(2, february);
        var noForeignItem = await _service.GetBudgetItemAsync(21, 2, february);
        var noWrongMonth = await _service.GetBudgetItemAsync(11, 1, january);

        Assert.Multiple(() =>
        {
            Assert.That(options.Select(option => option.Month), Is.EqualTo(new[] { february, january }));
            Assert.That(options.All(option => option.IsFinalized), Is.True);
            Assert.That(scoped!.Month, Is.EqualTo(february));
            Assert.That(scoped.BudgetItemCount, Is.EqualTo(2));
            Assert.That(scopedItem!.Amount, Is.EqualTo(200m));
            Assert.That(scopedItem.TransactionCount, Is.Zero);
            Assert.That(scopedItem.SpentAmount, Is.Zero);
            Assert.That(noForeignPeriod, Is.Null);
            Assert.That(noForeignItem, Is.Null);
            Assert.That(noWrongMonth, Is.Null);
        });
        await _capitecBankService.DidNotReceive().GetTransactionsAsync(
            Arg.Any<CapitecBankTransactionFilter>(), Arg.Any<CancellationToken>());
        await _discoveryBankService.DidNotReceive().GetTransactionsAsync(
            Arg.Any<DiscoveryBankTransactionFilter>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ScopedBudgetPaths_UseFewerBudgetStoreQueriesWithIdenticalTotals()
    {
        var january = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var selectedMonth = january.AddMonths(5);
        var budget = CreateBudgetEntity(1, CurrentUserId, january);
        budget.ToMonth = selectedMonth;
        _budgetsDb.Budgets.Add(budget);

        for (var month = january; month <= selectedMonth; month = month.AddMonths(1))
        {
            for (var index = 0; index < 6; index++)
            {
                var item = CreateBudgetItemEntity(month.Month * 10 + index, CurrentUserId, budget, month);
                item.Name = $"Item {index}";
                item.Amount = 200m;
                if (index > 0)
                {
                    item.Rules.Add(new BudgetRuleEntity
                    {
                        UserId = CurrentUserId,
                        Provider = "Capitec",
                        Category = "Food"
                    });
                }

                _budgetsDb.BudgetItems.Add(item);
            }
        }

        await _budgetsDb.SaveChangesAsync();
        _capitecBankService.GetTransactionsAsync(Arg.Any<CapitecBankTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns([CreateCapitecTransaction(1, selectedMonth, "Corner Market", "Food", 125.50m)]);

        // Prime EF's query compilation before recording elapsed time.
        await _service.GetBudgetsAsync();
        await _service.GetBudgetItemsAsync(selectedMonth, null);
        await _service.GetBudgetPeriodOptionsAsync();
        await _service.GetBudgetPeriodAsync(1, selectedMonth);
        await _service.GetBudgetItemsForPeriodAsync(1, selectedMonth);
        await _service.GetBudgetItemAsync(60, 1, selectedMonth);
        await _service.GetBudgetItemTransactionsAsync(61);

        async Task FewerQueries(string scenario, Func<Task> oldPath, Func<Task> scopedPath)
        {
            _commandCounter.Reset();
            var elapsed = Stopwatch.StartNew();
            await oldPath();
            var oldMilliseconds = elapsed.Elapsed.TotalMilliseconds;
            var oldCount = _commandCounter.ReadCount;
            _commandCounter.Reset();
            elapsed.Restart();
            await scopedPath();
            TestContext.Out.WriteLine(
                $"{scenario}: budget SQL reads {oldCount} -> {_commandCounter.ReadCount}; " +
                $"elapsed (local SQLite) {oldMilliseconds:F1} ms -> {elapsed.Elapsed.TotalMilliseconds:F1} ms.");
            Assert.That(_commandCounter.ReadCount, Is.LessThan(oldCount));
        }

        await FewerQueries("Open Budgets", async () =>
        {
            await _service.GetBudgetsAsync();
            await _service.GetBudgetItemsAsync(selectedMonth, null);
        }, async () =>
        {
            await _service.GetBudgetPeriodOptionsAsync();
            await _service.GetBudgetPeriodAsync(1, selectedMonth);
            await _service.GetBudgetItemsForPeriodAsync(1, selectedMonth);
        });

        await FewerQueries("Change month", async () =>
        {
            await _service.GetBudgetsAsync();
            await _service.GetBudgetItemsAsync(january, null);
        }, async () =>
        {
            await _service.GetBudgetPeriodAsync(1, january);
            await _service.GetBudgetItemsForPeriodAsync(1, january);
        });

        foreach (var itemId in new[] { 60, 61 })
        {
            BudgetItem? baseline = null;
            BudgetItem? scoped = null;
            await FewerQueries($"Open item {itemId}", async () =>
            {
                await _service.GetBudgetsAsync();
                baseline = (await _service.GetBudgetItemsAsync(selectedMonth, null)).Single(item => item.Id == itemId);
                await _service.GetBudgetItemTransactionsAsync(itemId);
            }, async () =>
            {
                await _service.GetBudgetPeriodAsync(1, selectedMonth);
                scoped = await _service.GetBudgetItemAsync(itemId, 1, selectedMonth);
                await _service.GetBudgetItemTransactionsAsync(itemId);
            });

            Assert.Multiple(() =>
            {
                Assert.That(scoped!.SpentAmount, Is.EqualTo(baseline!.SpentAmount));
                Assert.That(scoped.TransactionCount, Is.EqualTo(baseline.TransactionCount));
                Assert.That(scoped.SpentAmount, Is.EqualTo(itemId == 60 ? 0m : 125.50m));
            });
        }
    }

    private sealed class BudgetCommandCounter : DbCommandInterceptor
    {
        public int ReadCount { get; private set; }
        public bool FinalizeBeforeBudgetDelete { get; set; }

        public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (FinalizeBeforeBudgetDelete && command.CommandText.StartsWith("DELETE FROM \"Budgets\"", StringComparison.Ordinal))
            {
                FinalizeBeforeBudgetDelete = false;
                // Simulate the finalization becoming visible to the guarded delete.
                using var finalize = command.Connection!.CreateCommand();
                finalize.Transaction = command.Transaction;
                finalize.CommandText = "UPDATE \"Budgets\" SET \"IsFinalized\" = 1 WHERE \"Id\" = 1";
                await finalize.ExecuteNonQueryAsync(cancellationToken);
            }

            return result;
        }

        public void Reset()
        {
            ReadCount = 0;
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            ReadCount++;
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    [Test]
    public async Task GetBudgetItemSpendSummariesAsync_ReturnsBoundedCustomerManagedItems()
    {
        var month = new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        var reportableItem = CreateBudgetItemEntity(11, CurrentUserId, budget, month);
        reportableItem.Name = "Groceries";
        reportableItem.Amount = 500m;
        reportableItem.Rules.Add(new BudgetRuleEntity
        {
            UserId = CurrentUserId,
            Provider = "Capitec",
            Category = "Food"
        });
        var systemItem = CreateBudgetItemEntity(12, CurrentUserId, budget, month);
        systemItem.IsSystemGenerated = true;
        var outsideRangeItem = CreateBudgetItemEntity(
            13,
            CurrentUserId,
            budget,
            month.AddMonths(-1));
        budget.BudgetItems.Add(reportableItem);
        budget.BudgetItems.Add(systemItem);
        budget.BudgetItems.Add(outsideRangeItem);
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();
        _capitecBankService
            .GetTransactionsAsync(
                Arg.Any<CapitecBankTransactionFilter>(),
                Arg.Any<CancellationToken>())
            .Returns(
            [
                CreateCapitecTransaction(
                    1,
                    month,
                    "Corner Market",
                    "Food",
                    125.50m)
            ]);

        var result = await _service.GetBudgetItemSpendSummariesAsync(month, month);

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(result[0].BudgetItemId, Is.EqualTo(11));
            Assert.That(result[0].BudgetId, Is.EqualTo(1));
            Assert.That(result[0].BudgetMonth, Is.EqualTo(month));
            Assert.That(result[0].Name, Is.EqualTo("Groceries"));
            Assert.That(result[0].Target, Is.EqualTo(500m));
            Assert.That(result[0].Spent, Is.EqualTo(125.50m));
        });
    }

    [Test]
    public async Task GetBudgetItemsAsync_ReturnsOnlyCurrentUsersItemsInDisplayOrder()
    {
        _budgetsDb.BudgetItems.AddRange(
            CreateStandaloneBudgetItem(1, CurrentUserId, "Zebra"),
            CreateStandaloneBudgetItem(2, CurrentUserId, "Alpha"),
            CreateStandaloneBudgetItem(3, "another-user", "Private"));
        await _budgetsDb.SaveChangesAsync();

        var result = await _service.GetBudgetItemsAsync();

        Assert.That(result.Select(item => item.Name), Is.EqualTo(new[] { "Alpha", "Zebra" }));
    }

    [TestCase("", 100, 1, true, true, "Budget item name is required.")]
    [TestCase("Food", 0, 1, true, true, "Budget item amount must be greater than zero.")]
    [TestCase("Food", 100, 0, true, true, "Choose the budget month that funds this budget.")]
    [TestCase("Food", 100, 1, false, true, "Budget item start and end dates are required.")]
    public void CreateBudgetItemAsync_WithInvalidBasicFields_Throws(
        string name,
        decimal amount,
        int budgetId,
        bool hasFromDate,
        bool hasToDate,
        string expectedMessage)
    {
        var request = CreateBudgetItemRequest() with
        {
            Name = name,
            Amount = amount,
            BudgetId = budgetId,
            FromDate = hasFromDate ? DateTime.Today : null,
            ToDate = hasToDate ? DateTime.Today : null
        };

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetItemAsync(request));

        Assert.That(exception!.Message, Is.EqualTo(expectedMessage));
    }

    [Test]
    public void CreateBudgetItemAsync_WhenStartDateIsAfterEndDate_Throws()
    {
        var request = CreateBudgetItemRequest() with
        {
            FromDate = DateTime.Today,
            ToDate = DateTime.Today.AddDays(-1)
        };

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetItemAsync(request));

        Assert.That(exception!.Message, Is.EqualTo("Budget item start date cannot be after the end date."));
    }

    [Test]
    public void CreateBudgetItemAsync_WithNoMatchingSource_Throws()
    {
        var request = CreateBudgetItemRequest() with { Rules = [] };

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetItemAsync(request));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Choose a category, add at least one budget item rule, or select one or more budget items."));
    }

    [Test]
    public void CreateBudgetItemAsync_WithEmptyRule_Throws()
    {
        var request = CreateBudgetItemRequest() with
        {
            Rules = [new CreateBudgetRuleRequest(null, null, null, null, null)]
        };

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetItemAsync(request));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Each budget rule must match a provider, category, or description."));
    }

    [Test]
    public void CreateBudgetItemAsync_WithDescriptionWithoutMatchType_Throws()
    {
        var request = CreateBudgetItemRequest() with
        {
            Rules = [new CreateBudgetRuleRequest(null, null, "Groceries", null, null)]
        };

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetItemAsync(request));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Each budget rule with a description must have a description match type."));
    }

    [Test]
    public void CreateBudgetItemAsync_WithSameIncludedAndExcludedComponent_Throws()
    {
        var request = CreateBudgetItemRequest() with
        {
            ComponentBudgetItemIds = [5],
            ExcludedComponentBudgetItemIds = [5]
        };

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetItemAsync(request));

        Assert.That(
            exception!.Message,
            Is.EqualTo("A budget item cannot include and exclude the same budget item."));
    }

    [Test]
    public void CreateBudgetItemAsync_WhenBudgetDoesNotExist_Throws()
    {
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetItemAsync(CreateBudgetItemRequest()));

        Assert.That(exception!.Message, Is.EqualTo("Budget month not found."));
    }

    [Test]
    public async Task CreateBudgetItemAsync_WhenAmountExceedsAvailableBudget_Throws()
    {
        var month = GetActiveSalaryMonth(PayDay);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        budget.Amount = 50m;
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();
        var request = CreateBudgetItemRequest(budget, month) with { Amount = 100m };

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetItemAsync(request));

        Assert.That(exception!.Message, Does.Contain("Only").And.Contain("is available"));
    }

    [Test]
    public async Task CreateBudgetItemAsync_WhenBudgetIsUncommitted_Throws()
    {
        var month = GetActiveSalaryMonth(PayDay);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        budget.IsCommitted = false;
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetItemAsync(CreateBudgetItemRequest(budget, month)));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Confirm the budget before creating budget items for it."));
    }

    [Test]
    public async Task CreateBudgetItemAsync_WhenBudgetIsFinalized_Throws()
    {
        var month = GetActiveSalaryMonth(PayDay);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        budget.IsFinalized = true;
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetItemAsync(CreateBudgetItemRequest(budget, month)));

        Assert.That(
            exception!.Message,
            Is.EqualTo(
                "This budget has been finalized. Its budget items can no longer be added, changed, or removed."));
    }

    [Test]
    public async Task CreateBudgetItemAsync_WhenBudgetMonthIsOutsideRange_Throws()
    {
        var activeMonth = GetActiveSalaryMonth(PayDay);
        var budget = CreateBudgetEntity(1, CurrentUserId, activeMonth.AddMonths(-1));
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetItemAsync(CreateBudgetItemRequest(budget, activeMonth)));

        Assert.That(
            exception!.Message,
            Is.EqualTo("The budget item's month is outside the budget date range."));
    }

    [Test]
    public async Task CreateBudgetItemAsync_WhenBudgetPeriodIsClosedButNotFinalized_PersistsItem()
    {
        var month = GetActiveSalaryMonth(PayDay).AddMonths(-1);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();

        var result = await _service.CreateBudgetItemAsync(CreateBudgetItemRequest(budget, month));

        Assert.Multiple(() =>
        {
            Assert.That(result.Name, Is.EqualTo("Food"));
            Assert.That(_budgetsDb.BudgetItems.Count(item => !item.IsSystemGenerated), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task CreateBudgetItemAsync_PersistsNormalizedItemAndRule()
    {
        var month = GetActiveSalaryMonth(PayDay);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();
        var request = CreateBudgetItemRequest(budget, month) with
        {
            Name = "  Groceries  ",
            Icon = "  cart  ",
            IsRecurring = true
        };

        var result = await _service.CreateBudgetItemAsync(request);

        var entity = await _budgetsDb.BudgetItems
            .Include(item => item.Rules)
            .SingleAsync(item => !item.IsSystemGenerated);
        Assert.Multiple(() =>
        {
            Assert.That(entity.Name, Is.EqualTo("Groceries"));
            Assert.That(entity.Icon, Is.EqualTo("cart"));
            Assert.That(entity.IsRecurring, Is.True);
            Assert.That(entity.Rules, Has.Count.EqualTo(1));
            Assert.That(result.Name, Is.EqualTo("Groceries"));
        });
    }

    [Test]
    public async Task CreateBudgetItemAsync_WhenSelectedComponentDoesNotExist_Throws()
    {
        var month = GetActiveSalaryMonth(PayDay);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();
        var request = CreateBudgetItemRequest(budget, month) with
        {
            Rules = [],
            ComponentBudgetItemIds = [999]
        };

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetItemAsync(request));

        Assert.That(
            exception!.Message,
            Is.EqualTo("One or more selected budget items could not be found."));
    }

    [Test]
    public async Task CreateBudgetItemAsync_WhenComponentsExceedParentAmount_Throws()
    {
        var month = GetActiveSalaryMonth(PayDay);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        var child = CreateBudgetItemEntity(1, CurrentUserId, budget, month);
        child.Amount = 200m;
        var period = GetBudgetPeriod(month, PayDay);
        child.FromDate = period.Start;
        child.ToDate = period.End;
        budget.BudgetItems.Add(child);
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();
        var request = CreateBudgetItemRequest(budget, month) with
        {
            Amount = 100m,
            Rules = [],
            ComponentBudgetItemIds = [child.Id]
        };

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetItemAsync(request));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Selected budget items cannot exceed the parent budget item amount."));
    }

    [Test]
    public async Task CreateBudgetItemAsync_WhenTransactionIsAlreadyAllocated_ThrowsOverlapError()
    {
        var month = GetActiveSalaryMonth(PayDay);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        var existing = CreateBudgetItemEntity(1, CurrentUserId, budget, month);
        var period = GetBudgetPeriod(month, PayDay);
        existing.Name = "Existing food";
        existing.FromDate = period.Start;
        existing.ToDate = period.End;
        existing.Rules.Add(
            new BudgetRuleEntity
            {
                UserId = CurrentUserId,
                Provider = "Capitec",
                Category = "Food"
            });
        budget.BudgetItems.Add(existing);
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();
        _capitecBankService
            .GetTransactionsAsync(Arg.Any<CapitecBankTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns(
            [
                CreateCapitecTransaction(
                    1,
                    DateTime.Today,
                    "Corner Market",
                    "Food",
                    125m)
            ]);
        var request = CreateBudgetItemRequest(budget, month) with
        {
            Name = "New food",
            Rules = [new CreateBudgetRuleRequest("Capitec", "Food", null, null, null)]
        };

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBudgetItemAsync(request));

        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Does.Contain("'New food' overlaps with 'Existing food'"));
            Assert.That(exception.Message, Does.Contain("A transaction can only belong to one budget."));
            Assert.That(
                _budgetsDb.BudgetItems.Count(item => !item.IsSystemGenerated),
                Is.EqualTo(1));
        });
    }

    [Test]
    public async Task UpdateBudgetItemAsync_WhenItemDoesNotExist_Throws()
    {
        var month = GetActiveSalaryMonth(PayDay);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateBudgetItemAsync(
                999,
                ToUpdateRequest(CreateBudgetItemRequest(budget, month))));

        Assert.That(exception!.Message, Is.EqualTo("Budget item not found."));
    }

    [Test]
    public async Task UpdateBudgetItemAsync_WhenItemIsSystemGenerated_Throws()
    {
        var month = GetActiveSalaryMonth(PayDay);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        var item = CreateBudgetItemEntity(1, CurrentUserId, budget, month);
        item.IsSystemGenerated = true;
        budget.BudgetItems.Add(item);
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateBudgetItemAsync(
                item.Id,
                ToUpdateRequest(CreateBudgetItemRequest(budget, month))));

        Assert.That(
            exception!.Message,
            Is.EqualTo("This budget item is managed by ZakaInsights and cannot be changed."));
    }

    [Test]
    public async Task UpdateBudgetItemAsync_WhenItemSelectsItselfAsComponent_Throws()
    {
        var month = GetActiveSalaryMonth(PayDay);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        var item = CreateBudgetItemEntity(1, CurrentUserId, budget, month);
        budget.BudgetItems.Add(item);
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();
        var request = ToUpdateRequest(CreateBudgetItemRequest(budget, month)) with
        {
            Rules = [],
            ComponentBudgetItemIds = [item.Id]
        };

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateBudgetItemAsync(item.Id, request));

        Assert.That(exception!.Message, Is.EqualTo("A budget item cannot be based on itself."));
    }

    [Test]
    public async Task UpdateBudgetItemAsync_WhenBudgetPeriodIsClosedButNotFinalized_UpdatesItem()
    {
        var month = GetActiveSalaryMonth(PayDay).AddMonths(-1);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        var item = CreateBudgetItemEntity(1, CurrentUserId, budget, month);
        budget.BudgetItems.Add(item);
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();
        var request = ToUpdateRequest(CreateBudgetItemRequest(budget, month)) with
        {
            Name = "Updated historical item"
        };

        var result = await _service.UpdateBudgetItemAsync(item.Id, request);

        Assert.Multiple(() =>
        {
            Assert.That(result.Name, Is.EqualTo("Updated historical item"));
            Assert.That(_budgetsDb.BudgetItems.Single().Name, Is.EqualTo("Updated historical item"));
        });
    }

    [Test]
    public async Task UpdateBudgetItemAsync_WhenBudgetIsFinalized_ThrowsWithoutChangingItem()
    {
        var month = GetActiveSalaryMonth(PayDay).AddMonths(-1);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        budget.IsFinalized = true;
        var item = CreateBudgetItemEntity(1, CurrentUserId, budget, month);
        budget.BudgetItems.Add(item);
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();
        var request = ToUpdateRequest(CreateBudgetItemRequest(budget, month)) with
        {
            Name = "Updated historical item"
        };

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateBudgetItemAsync(item.Id, request));

        Assert.Multiple(() =>
        {
            Assert.That(
                exception!.Message,
                Is.EqualTo(
                    "This budget has been finalized. Its budget items can no longer be added, changed, or removed."));
            Assert.That(_budgetsDb.BudgetItems.Single().Name, Is.EqualTo("Food"));
        });
    }

    [Test]
    public async Task UpdateBudgetItemAsync_ReplacesEditableFieldsAndRules()
    {
        var month = GetActiveSalaryMonth(PayDay);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        var item = CreateBudgetItemEntity(1, CurrentUserId, budget, month);
        item.Rules.Add(
            new BudgetRuleEntity
            {
                UserId = CurrentUserId,
                Provider = "Discovery"
            });
        budget.BudgetItems.Add(item);
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();
        var request = ToUpdateRequest(CreateBudgetItemRequest(budget, month)) with
        {
            Name = "  Updated food  ",
            Amount = 150m,
            Icon = "  restaurant  ",
            IsMinimumAmount = true
        };

        var result = await _service.UpdateBudgetItemAsync(item.Id, request);

        var saved = await _budgetsDb.BudgetItems
            .Include(budgetItem => budgetItem.Rules)
            .SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(saved.Name, Is.EqualTo("Updated food"));
            Assert.That(saved.Amount, Is.EqualTo(150m));
            Assert.That(saved.Icon, Is.EqualTo("restaurant"));
            Assert.That(saved.IsMinimumAmount, Is.True);
            Assert.That(saved.Rules.Single().Provider, Is.EqualTo("Capitec"));
            Assert.That(result.Name, Is.EqualTo("Updated food"));
        });
    }

    [Test]
    public async Task DeleteBudgetItemAsync_WhenItemDoesNotExist_IsNoOp()
    {
        await _service.DeleteBudgetItemAsync(999);

        Assert.That(_budgetsDb.BudgetItems.Count(), Is.Zero);
    }

    [Test]
    public async Task DeleteBudgetItemAsync_WhenItemIsSystemGenerated_Throws()
    {
        var item = CreateStandaloneBudgetItem(1, CurrentUserId);
        item.IsSystemGenerated = true;
        _budgetsDb.BudgetItems.Add(item);
        await _budgetsDb.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.DeleteBudgetItemAsync(1));

        Assert.That(
            exception!.Message,
            Is.EqualTo("This budget item is managed by ZakaInsights and cannot be removed."));
    }

    [Test]
    public async Task DeleteBudgetItemAsync_WhenUsedAsComponent_Throws()
    {
        var child = CreateStandaloneBudgetItem(1, CurrentUserId);
        var parent = CreateStandaloneBudgetItem(2, CurrentUserId);
        parent.Components.Add(
            new BudgetComponentEntity
            {
                UserId = CurrentUserId,
                ChildBudgetItem = child,
                ChildBudgetItemId = child.Id
            });
        _budgetsDb.BudgetItems.AddRange(child, parent);
        await _budgetsDb.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.DeleteBudgetItemAsync(1));

        Assert.That(
            exception!.Message,
            Is.EqualTo("This budget item is used by another budget item and cannot be removed."));
    }

    [Test]
    public async Task DeleteBudgetItemAsync_WhenOwningBudgetIsFinalized_Throws()
    {
        var month = GetActiveSalaryMonth(PayDay);
        var budget = CreateBudgetEntity(1, CurrentUserId, month);
        budget.IsFinalized = true;
        var item = CreateBudgetItemEntity(1, CurrentUserId, budget, month);
        budget.BudgetItems.Add(item);
        _budgetsDb.Budgets.Add(budget);
        await _budgetsDb.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.DeleteBudgetItemAsync(item.Id));

        Assert.That(
            exception!.Message,
            Is.EqualTo(
                "This budget has been finalized. Its budget items can no longer be added, changed, or removed."));
    }

    [Test]
    public async Task DeleteBudgetItemAsync_DeletesCurrentUsersOrdinaryItem()
    {
        _budgetsDb.BudgetItems.Add(CreateStandaloneBudgetItem(1, CurrentUserId));
        await _budgetsDb.SaveChangesAsync();

        await _service.DeleteBudgetItemAsync(1);

        Assert.That(_budgetsDb.BudgetItems.Count(), Is.Zero);
    }

    [Test]
    public void GetBudgetItemTransactionsAsync_WhenItemDoesNotExist_Throws()
    {
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.GetBudgetItemTransactionsAsync(999));

        Assert.That(exception!.Message, Is.EqualTo("Budget item not found."));
    }

    [Test]
    public async Task GetBudgetItemTransactionsAsync_WithNoSources_ReturnsEmpty()
    {
        _budgetsDb.BudgetItems.Add(CreateStandaloneBudgetItem(1, CurrentUserId));
        await _budgetsDb.SaveChangesAsync();

        var result = await _service.GetBudgetItemTransactionsAsync(1);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetBudgetItemTransactionsAsync_AppliesProviderCategoryAndDescriptionRule()
    {
        var item = CreateStandaloneBudgetItem(1, CurrentUserId);
        item.FromDate = new DateTime(2026, 7, 1);
        item.ToDate = new DateTime(2026, 7, 31);
        item.Rules.Add(
            new BudgetRuleEntity
            {
                UserId = CurrentUserId,
                Provider = "Capitec",
                Category = "Food",
                DescriptionValue = "Corner Market",
                DescriptionMatchType = EntityDescriptionMatchType.Contains
            });
        _budgetsDb.BudgetItems.Add(item);
        await _budgetsDb.SaveChangesAsync();
        _capitecBankService
            .GetTransactionsAsync(Arg.Any<CapitecBankTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns(
            [
                CreateCapitecTransaction(1, new DateTime(2026, 7, 10), "Corner MarketABC424720430", "Food", 125m)
                    with
                    {
                        NameOverride = "Corner Market"
                    },
                CreateCapitecTransaction(2, new DateTime(2026, 7, 11), "XCorner MarketABC424720430", "Food", 80m),
                CreateCapitecTransaction(3, new DateTime(2026, 7, 12), "Fuel Station", "Transport", 80m)
            ]);

        var result = await _service.GetBudgetItemTransactionsAsync(item.Id);

        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result.Single().Description, Is.EqualTo("Corner MarketABC424720430"));
            Assert.That(result.Single().Amount, Is.EqualTo(125m));
            Assert.That(result.Single().Name, Is.EqualTo("Corner Market"));
        });
    }

    [Test]
    public async Task GetBudgetItemTransactionsAsync_WhenLedgerDetailsRequested_PreservesProviderAndSplitIdentity()
    {
        var date = new DateTime(2026, 7, 10);
        var item = CreateStandaloneBudgetItem(1, CurrentUserId);
        var from = date.Date.AddDays(-1);
        item.FromDate = from;
        item.ToDate = date.Date.AddDays(1);
        item.Rules.Add(new BudgetRuleEntity { UserId = CurrentUserId, Category = "Food" });
        _budgetsDb.BudgetItems.Add(item);
        await _budgetsDb.SaveChangesAsync();

        var capitec = CreateCapitecTransaction(5, date, "Market", "Food", 125m) with
        {
            OriginalDescription = "Original market",
            DescriptionOverride = "Market",
            NameOverride = "Groceries",
            ParentTransactionId = 99
        };
        var discovery = new DiscoveryBankTransaction(5, "8899", date, "Food", "Food", null, null,
            "Market", "Market", null, "Statement", 125m, false);
        _capitecBankService.GetTransactionsAsync(Arg.Any<CapitecBankTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns([capitec]);
        _discoveryBankService.GetTransactionsAsync(Arg.Any<DiscoveryBankTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns([discovery]);

        var normal = await _service.GetBudgetItemTransactionsAsync(item.Id);
        var withLedger = await _service.GetBudgetItemTransactionsAsync(item.Id, includeLedgerTransaction: true);
        var capitecRecord = withLedger.Single(row => row.LedgerTransaction?.Provider == "capitec").LedgerTransaction!;
        var discoveryRecord = withLedger.Single(row => row.LedgerTransaction?.Provider == "discovery").LedgerTransaction!;

        Assert.Multiple(() =>
        {
            Assert.That(normal, Has.All.Property("LedgerTransaction").Null);
            Assert.That(withLedger.Select(row => row with { LedgerTransaction = null }), Is.EqualTo(normal));
            Assert.That(capitecRecord.Id, Is.EqualTo(5));
            Assert.That(capitecRecord.ParentTransactionId, Is.EqualTo(99));
            Assert.That(capitecRecord.OriginalDescription, Is.EqualTo("Original market"));
            Assert.That(capitecRecord.DescriptionOverride, Is.EqualTo("Market"));
            Assert.That(capitecRecord.NameOverride, Is.EqualTo("Groceries"));
            Assert.That(discoveryRecord.Id, Is.EqualTo(5));
            Assert.That(discoveryRecord.AccountNumber, Is.EqualTo("8899"));
            Assert.That(discoveryRecord.ParentTransactionId, Is.Null);
        });
    }

    [Test]
    public void GetBudgetItemTransactionsAsync_WithLedgerDetailsForAnotherUser_RejectsTheRequest()
    {
        _budgetsDb.BudgetItems.Add(CreateStandaloneBudgetItem(1, "another-user"));
        _budgetsDb.SaveChanges();

        Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.GetBudgetItemTransactionsAsync(1, includeLedgerTransaction: true));
    }

    [Test]
    public async Task EnsureCategoryBudgetItemsRemainValidAsync_WhenCategoryIsUnused_IsNoOp()
    {
        await _service.EnsureCategoryBudgetItemsRemainValidAsync(999);

        _categorizationService.DidNotReceiveWithAnyArgs();
    }

    [Test]
    public async Task DeleteUserDataAsync_DeletesOnlySpecifiedUsersBudgetsAndItems()
    {
        var ownBudget = CreateBudgetEntity(1, CurrentUserId, new DateTime(2026, 1, 1));
        ownBudget.BudgetItems.Add(CreateBudgetItemEntity(1, CurrentUserId, ownBudget, ownBudget.FromMonth));
        var otherBudget = CreateBudgetEntity(2, "another-user", new DateTime(2026, 2, 1));
        otherBudget.BudgetItems.Add(CreateBudgetItemEntity(2, "another-user", otherBudget, otherBudget.FromMonth));
        _budgetsDb.Budgets.AddRange(ownBudget, otherBudget);
        await _budgetsDb.SaveChangesAsync();
        _budgetsDb.ChangeTracker.Clear();

        await _service.DeleteUserDataAsync(CurrentUserId);

        Assert.Multiple(() =>
        {
            Assert.That(_budgetsDb.Budgets.Select(item => item.UserId), Is.EqualTo(new[] { "another-user" }));
            Assert.That(_budgetsDb.BudgetItems.Select(item => item.UserId), Is.EqualTo(new[] { "another-user" }));
        });
    }

    [Test]
    public async Task CreateStartedBudgetPeriodsAsync_IsIdempotentForActiveBudget()
    {
        var month = GetActiveSalaryMonth(PayDay);
        _budgetsDb.Budgets.Add(CreateBudgetEntity(1, CurrentUserId, month));
        await _budgetsDb.SaveChangesAsync();

        var first = await _service.CreateStartedBudgetPeriodsAsync();
        var second = await _service.CreateStartedBudgetPeriodsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(first.CreatedPeriods, Has.Count.EqualTo(1));
            Assert.That(first.ActiveSalaryPeriodExists, Is.True);
            Assert.That(second.CreatedPeriods, Is.Empty);
            Assert.That(_budgetsDb.BudgetItems.Count(item => item.IsSystemGenerated), Is.EqualTo(2));
        });
    }

    private static CreateBudgetItemRequest CreateBudgetItemRequest(
        BudgetEntity? budget = null,
        DateTime? budgetMonth = null)
    {
        var month = budgetMonth ?? GetActiveSalaryMonth(PayDay);
        var period = GetBudgetPeriod(month, PayDay);
        return new CreateBudgetItemRequest(
            "Food",
            100m,
            budget?.Id ?? 1,
            month,
            period.Start,
            period.End,
            false,
            false,
            null,
            [new CreateBudgetRuleRequest("Capitec", null, null, null, null)],
            [],
            []);
    }

    private static UpdateBudgetItemRequest ToUpdateRequest(CreateBudgetItemRequest request) =>
        new(
            request.Name,
            request.Amount,
            request.BudgetId,
            request.BudgetMonth,
            request.FromDate,
            request.ToDate,
            request.IsRecurring,
            request.IsMinimumAmount,
            request.TransactionCategoryId,
            request.Rules,
            request.ComponentBudgetItemIds,
            request.ExcludedComponentBudgetItemIds,
            request.Icon);

    private static BudgetEntity CreateBudgetEntity(
        int id,
        string userId,
        DateTime month) =>
        new()
        {
            Id = id,
            UserId = userId,
            Amount = 1_000m,
            PayDay = PayDay,
            FromMonth = DateTime.SpecifyKind(new DateTime(month.Year, month.Month, 1), DateTimeKind.Utc),
            ToMonth = DateTime.SpecifyKind(new DateTime(month.Year, month.Month, 1), DateTimeKind.Utc),
            IsCommitted = true,
            CreatedAtUtc = DateTime.UtcNow
        };

    private static BudgetItemEntity CreateBudgetItemEntity(
        int id,
        string userId,
        BudgetEntity budget,
        DateTime month) =>
        new()
        {
            Id = id,
            UserId = userId,
            Name = "Food",
            Icon = "budget",
            Amount = 100m,
            Budget = budget,
            BudgetId = budget.Id,
            BudgetMonth = month,
            FromDate = month,
            ToDate = month.AddDays(1),
            CreatedAtUtc = DateTime.UtcNow
        };

    private static BudgetItemEntity CreateStandaloneBudgetItem(
        int id,
        string userId,
        string name = "Food") =>
        new()
        {
            Id = id,
            UserId = userId,
            Name = name,
            Icon = "budget",
            Amount = 100m,
            CreatedAtUtc = DateTime.UtcNow
        };

    private static CapitecBankTransaction CreateCapitecTransaction(
        int id,
        DateTime date,
        string description,
        string classification,
        decimal moneyOut) =>
        new(
            id,
            "1234",
            date,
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

    private static PaySlip CreatePaySlip(DateTime salaryMonth, decimal nettPay) =>
        new(
            1,
            "Sage",
            salaryMonth,
            nettPay,
            nettPay,
            0m,
            nettPay,
            DateTime.UtcNow,
            null,
            [],
            [],
            []);

    private static DateTime GetActiveSalaryMonth(int payDay)
    {
        var today = DateTime.Today;
        var currentMonth = new DateTime(today.Year, today.Month, 1);
        for (var offset = -1; offset <= 2; offset++)
        {
            var month = currentMonth.AddMonths(offset);
            var period = GetBudgetPeriod(month, payDay);
            if (period.Start.Date <= today && today <= period.End.Date)
            {
                return DateTime.SpecifyKind(month, DateTimeKind.Utc);
            }
        }

        throw new InvalidOperationException("Could not determine the active salary month.");
    }

    private static (DateTime Start, DateTime End) GetBudgetPeriod(DateTime salaryMonth, int payDay)
    {
        var nextPayDay = new DateTime(
            salaryMonth.Year,
            salaryMonth.Month,
            Math.Min(payDay, DateTime.DaysInMonth(salaryMonth.Year, salaryMonth.Month)));
        var previousMonth = salaryMonth.AddMonths(-1);
        var start = new DateTime(
            previousMonth.Year,
            previousMonth.Month,
            Math.Min(payDay, DateTime.DaysInMonth(previousMonth.Year, previousMonth.Month)));
        return (
            DateTime.SpecifyKind(start, DateTimeKind.Utc),
            DateTime.SpecifyKind(nextPayDay.AddDays(-1), DateTimeKind.Utc));
    }
}
