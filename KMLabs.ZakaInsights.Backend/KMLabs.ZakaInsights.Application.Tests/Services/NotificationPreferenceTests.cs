using KMLabs.Notifications.Interfaces;
using KMLabs.Queueing.Interfaces;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Models.Budgets;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Entities;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Documents;
using KMLabs.ZakaInsights.DTOs.Features;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Domain.Settings;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

[TestFixture]
internal sealed class NotificationPreferenceTests
{
    private const string UserId = "notification-user";

    private SqliteConnection _connection = null!;
    private SqliteConnection _settingsConnection = null!;
    private AuthDbContext _db = null!;
    private SettingsDbContext _settingsDb = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _settingsConnection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        await _settingsConnection.OpenAsync();
        _db = new AuthDbContext(
            new DbContextOptionsBuilder<AuthDbContext>()
                .UseSqlite(_connection)
                .Options,
            new TestDataEncryptor());
        await _db.Database.EnsureCreatedAsync();
        _settingsDb = new SettingsDbContext(
            new DbContextOptionsBuilder<SettingsDbContext>()
                .UseSqlite(_settingsConnection)
                .Options,
            new TestDataEncryptor());
        await _settingsDb.Database.EnsureCreatedAsync();
        _db.Users.Add(new AuthUser
        {
            Id = UserId,
            Name = "Nandi",
            Surname = "Tester",
            Email = "nandi@example.com",
            NormalizedEmail = "NANDI@EXAMPLE.COM",
            EmailVerified = true,
            CreatedAt = new DateTime(2026, 7, 1, 8, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2026, 7, 1, 8, 0, 0, DateTimeKind.Utc)
        });
        await _db.SaveChangesAsync();
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _settingsDb.DisposeAsync();
        await _connection.DisposeAsync();
        await _settingsConnection.DisposeAsync();
    }

    [Test]
    public async Task GetNotificationSettingsAsync_WhenNoSettingsExist_ReturnsSafeDefaults()
    {
        var service = CreateUserSettingsService();

        var result = await service.GetNotificationSettingsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.PaySlipUploadRemindersEnabled, Is.False);
            Assert.That(result.BudgetPeriodUpdatesEnabled, Is.True);
            Assert.That(result.BudgetFinalizationUpdatesEnabled, Is.True);
            Assert.That(result.GeneratedReportEmailsEnabled, Is.True);
        });
    }

    [Test]
    public async Task GetChatHistoryRetentionPeriodAsync_WhenNoSettingsExist_ReturnsNever()
    {
        var service = CreateUserSettingsService();

        var result = await service.GetChatHistoryRetentionPeriodAsync();

        Assert.That(result, Is.EqualTo(ChatHistoryRetentionPeriod.Never));
    }

    [Test]
    public async Task IsFinancialAdvisorEnabledAsync_WhenNoSettingsExist_ReturnsFalse()
    {
        var service = CreateUserSettingsService();

        var result = await service.IsFinancialAdvisorEnabledAsync();

        Assert.That(result, Is.False);
    }

    [Test]
    public async Task UpdateFinancialAdvisorEnabledAsync_WhenEnabled_PersistsSelection()
    {
        var service = CreateUserSettingsService();

        var result = await service.UpdateFinancialAdvisorEnabledAsync(true);

        _db.ChangeTracker.Clear();
        var persisted = await _settingsDb.UserSettings.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(persisted.FinancialAdvisorEnabled, Is.True);
            Assert.That(persisted.UpdatedAt, Is.Not.EqualTo(default(DateTime)));
        });
    }

    [Test]
    public async Task IsExternalResearchEnabledAsync_WhenNoSettingsExist_ReturnsFalse()
    {
        var service = CreateUserSettingsService();

        var result = await service.IsExternalResearchEnabledAsync();

        Assert.That(result, Is.False);
    }

    [Test]
    public async Task UpdateExternalResearchEnabledAsync_WhenEnabled_PersistsSelection()
    {
        var service = CreateUserSettingsService();

        var result = await service.UpdateExternalResearchEnabledAsync(true);

        _settingsDb.ChangeTracker.Clear();
        var persisted = await _settingsDb.UserSettings.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(persisted.ExternalResearchEnabled, Is.True);
            Assert.That(persisted.UpdatedAt, Is.Not.EqualTo(default(DateTime)));
        });
    }

    [Test]
    public async Task UpdateChatHistoryRetentionPeriodAsync_WithValidPeriod_PersistsSelection()
    {
        var service = CreateUserSettingsService();

        var result = await service.UpdateChatHistoryRetentionPeriodAsync(
            ChatHistoryRetentionPeriod.OneMonth);

        _db.ChangeTracker.Clear();
        var persisted = await _settingsDb.UserSettings.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ChatHistoryRetentionPeriod.OneMonth));
            Assert.That(
                persisted.ChatHistoryRetentionPeriod,
                Is.EqualTo(ChatHistoryRetentionPeriod.OneMonth));
            Assert.That(persisted.UpdatedAt, Is.Not.EqualTo(default(DateTime)));
        });
    }

    [Test]
    public void UpdateChatHistoryRetentionPeriodAsync_WithInvalidPeriod_RejectsWithoutPersistence()
    {
        var service = CreateUserSettingsService();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.UpdateChatHistoryRetentionPeriodAsync((ChatHistoryRetentionPeriod)99));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Select a valid chat history duration."));
        Assert.That(_settingsDb.UserSettings, Is.Empty);
    }

    [Test]
    public async Task GetFinancialSettingsAsync_WhenNoSettingsExist_ReturnsPreviousMonthComparison()
    {
        var service = CreateUserSettingsService();

        var result = await service.GetFinancialSettingsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.InternalTransferMatchingEnabled, Is.True);
            Assert.That(result.CrossBankTransferMatchingEnabled, Is.True);
            Assert.That(result.UnprocessedTransactionsEnabled, Is.True);
            Assert.That(result.SpendingAnalysisPeriod, Is.EqualTo(SpendingAnalysisPeriod.PreviousMonth));
            Assert.That(result.SavingsContributionPeriod, Is.EqualTo(SavingsContributionPeriod.PreviousMonth));
            Assert.That(result.ReportContent.IncludeBudgets, Is.True);
            Assert.That(result.ReportContent.IncludeIncomeBreakdown, Is.True);
            Assert.That(result.ReportContent.IncludeTransactionsBreakdown, Is.True);
            Assert.That(result.ReportContent.IncludeSavingsBreakdown, Is.True);
            Assert.That(result.ReportContent.IncludeBenefits, Is.True);
            Assert.That(result.ReportContent.IncludeAiInsights, Is.False);
            Assert.That(result.InterimBudgetReportsEnabled, Is.False);
        });
    }

    [Test]
    public async Task UpdateFinancialSettingsAsync_WithSixMonthComparison_PersistsEverySetting()
    {
        var service = CreateUserSettingsService();
        var request = new FinancialSettings(
            false,
            true,
            SpendingAnalysisPeriod.SixMonths,
            new BudgetReportContentSettings(
                includeBudgets: true,
                includeIncomeBreakdown: false,
                includeTransactionsBreakdown: false,
                includeSavingsBreakdown: false,
                includeAiInsights: true,
                includeBenefits: false),
            SavingsContributionPeriod.SixMonths,
            unprocessedTransactionsEnabled: false,
            interimBudgetReportsEnabled: true);

        var result = await service.UpdateFinancialSettingsAsync(request);

        _db.ChangeTracker.Clear();
        var persisted = await _settingsDb.UserSettings.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(request));
            Assert.That(persisted.InternalTransferMatchingEnabled, Is.False);
            Assert.That(persisted.CrossBankTransferMatchingEnabled, Is.True);
            Assert.That(persisted.UnprocessedTransactionsEnabled, Is.False);
            Assert.That(persisted.SpendingAnalysisPeriod, Is.EqualTo(SpendingAnalysisPeriod.SixMonths));
            Assert.That(persisted.SavingsContributionPeriod, Is.EqualTo(SavingsContributionPeriod.SixMonths));
            Assert.That(persisted.BudgetReportIncomeBreakdownEnabled, Is.False);
            Assert.That(persisted.BudgetReportTransactionsBreakdownEnabled, Is.False);
            Assert.That(persisted.BudgetReportSavingsBreakdownEnabled, Is.False);
            Assert.That(persisted.BudgetReportBenefitsEnabled, Is.False);
            Assert.That(persisted.BudgetReportAiInsightsEnabled, Is.True);
            Assert.That(persisted.InterimBudgetReportsEnabled, Is.True);
        });
    }

    [Test]
    public void UpdateFinancialSettingsAsync_WhenBudgetsAreDisabled_RejectsWithoutPersistence()
    {
        var service = CreateUserSettingsService();
        var request = new FinancialSettings(
            true,
            true,
            SpendingAnalysisPeriod.PreviousMonth,
            new BudgetReportContentSettings(includeBudgets: false));

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => service.UpdateFinancialSettingsAsync(request));

        Assert.That(exception!.Message, Is.EqualTo("Budgets must be included in generated reports."));
        Assert.That(_settingsDb.UserSettings, Is.Empty);
    }

    [Test]
    public void UpdateFinancialSettingsAsync_WithInvalidComparison_RejectsWithoutPersistence()
    {
        var service = CreateUserSettingsService();
        var request = new FinancialSettings(true, true, (SpendingAnalysisPeriod)99);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => service.UpdateFinancialSettingsAsync(request));

        Assert.That(exception!.Message, Is.EqualTo("Select a valid spending analysis period."));
        Assert.That(_settingsDb.UserSettings, Is.Empty);
    }

    [Test]
    public void UpdateFinancialSettingsAsync_WithInvalidSavingsContributionPeriod_RejectsWithoutPersistence()
    {
        var service = CreateUserSettingsService();
        var request = new FinancialSettings(
            true,
            true,
            SpendingAnalysisPeriod.PreviousMonth,
            savingsContributionPeriod: (SavingsContributionPeriod)99);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => service.UpdateFinancialSettingsAsync(request));

        Assert.That(exception!.Message, Is.EqualTo("Select a valid savings contribution period."));
        Assert.That(_settingsDb.UserSettings, Is.Empty);
    }

    [Test]
    public async Task UpdateNotificationSettingsAsync_PersistsEveryOptionalEmailPreference()
    {
        var service = CreateUserSettingsService();
        var request = new UpdateNotificationSettingsRequest(true, false, true, false);

        var result = await service.UpdateNotificationSettingsAsync(request);

        _db.ChangeTracker.Clear();
        var persisted = await _settingsDb.UserSettings.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(result.PaySlipUploadRemindersEnabled, Is.True);
            Assert.That(result.BudgetPeriodUpdatesEnabled, Is.False);
            Assert.That(result.BudgetFinalizationUpdatesEnabled, Is.True);
            Assert.That(result.GeneratedReportEmailsEnabled, Is.False);
            Assert.That(persisted.PaySlipUploadRemindersEnabled, Is.True);
            Assert.That(persisted.BudgetPeriodUpdatesEnabled, Is.False);
            Assert.That(persisted.BudgetFinalizationUpdatesEnabled, Is.True);
            Assert.That(persisted.GeneratedReportEmailsEnabled, Is.False);
            Assert.That(persisted.UpdatedAt, Is.Not.EqualTo(default(DateTime)));
        });
    }

    [Test]
    public async Task NotifyBudgetPeriodsCreatedAsync_WhenDisabled_SkipsRenderingAndEmail()
    {
        await AddSettingsAsync(settings => settings.BudgetPeriodUpdatesEnabled = false);
        var emailSender = Substitute.For<IEmailSender>();
        var renderer = Substitute.For<IRazorComponentRenderer>();
        var service = new BudgetPeriodNotificationService(
            _db,
            _settingsDb,
            emailSender,
            renderer,
            NullLogger<BudgetPeriodNotificationService>.Instance);

        await service.NotifyBudgetPeriodsCreatedAsync(
        [
            new CreatedBudgetPeriod(
                UserId,
                new DateTime(2026, 8, 1),
                new DateTime(2026, 7, 25),
                new DateTime(2026, 8, 24),
                4)
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(renderer.ReceivedCalls(), Is.Empty);
            Assert.That(emailSender.ReceivedCalls(), Is.Empty);
        });
    }

    [Test]
    public async Task NotifyAsync_WhenBudgetFinalizationUpdatesDisabled_SkipsBudgetLookupAndEmail()
    {
        await AddSettingsAsync(settings => settings.BudgetFinalizationUpdatesEnabled = false);
        var budgetService = Substitute.For<IBudgetService>();
        var emailSender = Substitute.For<IEmailSender>();
        var renderer = Substitute.For<IRazorComponentRenderer>();
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(UserId);
        var service = new BudgetFinalizationNotificationService(
            _db,
            _settingsDb,
            budgetService,
            currentUser,
            emailSender,
            renderer);

        await service.NotifyAsync(42);

        Assert.Multiple(() =>
        {
            Assert.That(budgetService.ReceivedCalls(), Is.Empty);
            Assert.That(renderer.ReceivedCalls(), Is.Empty);
            Assert.That(emailSender.ReceivedCalls(), Is.Empty);
        });
    }

    [Test]
    public async Task DeliverFinalizedAsync_WhenGeneratedReportEmailsDisabled_GeneratesWithoutEmail()
    {
        await AddSettingsAsync(settings => settings.GeneratedReportEmailsEnabled = false);
        var documentGenerationService = Substitute.For<IDocumentGenerationService>();
        var budgetService = Substitute.For<IBudgetService>();
        budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new Budget(
                    42,
                    25_000m,
                    25,
                    new DateTime(2026, 7, 1),
                    new DateTime(2026, 7, 1),
                    true,
                    true,
                    new DateTime(2026, 7, 1),
                    new DateTime(2026, 6, 25),
                    new DateTime(2026, 7, 24),
                    20_000m,
                    5_000m,
                    4)
            ]);
        documentGenerationService.GenerateFinalizedAsync(
                42,
                Arg.Any<CancellationToken>())
            .Returns(new GeneratedDocument("budget.pdf", "application/pdf", [1, 2, 3]));
        var emailSender = Substitute.For<IBudgetDocumentEmailSender>();
        var renderer = Substitute.For<IRazorComponentRenderer>();
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(UserId);
        var service = new BudgetDocumentDeliveryService(
            _db,
            _settingsDb,
            Substitute.For<IUserExecutionContext>(),
            currentUser,
            documentGenerationService,
            budgetService,
            new BudgetDocumentDeliveryDefaults(
                25,
                new TimeOnly(8, 0),
                TimeZoneInfo.Utc),
            emailSender,
            renderer,
            Substitute.For<IMessageQueuePublisher>(),
            Microsoft.Extensions.Options.Options.Create(
                new BudgetFinalizationQueueOptions { QueueName = "budget-finalization" }),
            CreateEnabledFeatureAvailability(),
            NullLogger<BudgetDocumentDeliveryService>.Instance);

        await service.DeliverFinalizedAsync(42);

        Assert.Multiple(() =>
        {
            Assert.That(budgetService.ReceivedCalls().Count(), Is.EqualTo(1));
            Assert.That(documentGenerationService.ReceivedCalls().Count(), Is.EqualTo(1));
            Assert.That(renderer.ReceivedCalls(), Is.Empty);
            Assert.That(emailSender.ReceivedCalls(), Is.Empty);
        });
    }

    [Test]
    public async Task DeliverInterimAsync_WithValidatedBudget_GeneratesInterimReportAndEmailsRegisteredUser()
    {
        await AddSettingsAsync(settings => settings.InterimBudgetReportsEnabled = true);
        var today = DateTime.Today;
        var budget = new Budget(
            57,
            25_000m,
            25,
            new DateTime(today.Year, today.Month, 1),
            new DateTime(today.Year, today.Month, 1),
            true,
            false,
            new DateTime(today.Year, today.Month, 1),
            today.AddDays(-10),
            today.AddDays(10),
            20_000m,
            5_000m,
            4);
        var documentGenerationService = Substitute.For<IDocumentGenerationService>();
        documentGenerationService.GenerateInterimAsync(
                budget.Id,
                today,
                Arg.Any<CancellationToken>())
            .Returns(new GeneratedDocument("progress.pdf", "application/pdf", [1, 2, 3]));
        var budgetService = Substitute.For<IBudgetService>();
        budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns([budget]);
        var emailSender = Substitute.For<IBudgetDocumentEmailSender>();
        var renderer = Substitute.For<IRazorComponentRenderer>();
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(UserId);
        var service = new BudgetDocumentDeliveryService(
            _db,
            _settingsDb,
            Substitute.For<IUserExecutionContext>(),
            currentUser,
            documentGenerationService,
            budgetService,
            new BudgetDocumentDeliveryDefaults(
                25,
                new TimeOnly(8, 0),
                TimeZoneInfo.Utc),
            emailSender,
            renderer,
            Substitute.For<IMessageQueuePublisher>(),
            Microsoft.Extensions.Options.Options.Create(
                new BudgetFinalizationQueueOptions { QueueName = "budget-finalization" }),
            CreateEnabledFeatureAvailability(),
            NullLogger<BudgetDocumentDeliveryService>.Instance);

        await service.DeliverInterimAsync(budget.Id, today);

        await documentGenerationService.Received(1).GenerateInterimAsync(
            budget.Id,
            today,
            Arg.Any<CancellationToken>());
        await emailSender.Received(1).SendAsync(
            "nandi@example.com",
            "Nandi",
            $"Your budget progress report through {today:dd MMMM yyyy}",
            Arg.Any<string>(),
            Arg.Is<IReadOnlyCollection<GeneratedDocument>>(documents =>
                documents.Count == 1 && documents.Single().FileName == "progress.pdf"),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task DeliverInterimAsync_WithoutMatchingBudget_DoesNotGenerateOrEmail()
    {
        _settingsDb.UserSettings.Add(new UserSettings
        {
            UserId = UserId,
            InterimBudgetReportsEnabled = true
        });
        await _settingsDb.SaveChangesAsync();
        var documentGenerationService = Substitute.For<IDocumentGenerationService>();
        var budgetService = Substitute.For<IBudgetService>();
        budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Budget>());
        var emailSender = Substitute.For<IBudgetDocumentEmailSender>();
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(UserId);
        var service = new BudgetDocumentDeliveryService(
            _db,
            _settingsDb,
            Substitute.For<IUserExecutionContext>(),
            currentUser,
            documentGenerationService,
            budgetService,
            new BudgetDocumentDeliveryDefaults(
                25,
                new TimeOnly(8, 0),
                TimeZoneInfo.Utc),
            emailSender,
            Substitute.For<IRazorComponentRenderer>(),
            Substitute.For<IMessageQueuePublisher>(),
            Microsoft.Extensions.Options.Options.Create(
                new BudgetFinalizationQueueOptions { QueueName = "budget-finalization" }),
            CreateEnabledFeatureAvailability(),
            NullLogger<BudgetDocumentDeliveryService>.Instance);

        var exception = Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.DeliverInterimAsync(57, DateTime.Today));

        Assert.That(
            exception!.Message,
            Is.EqualTo("The budget for the requested progress report was not found."));
        Assert.Multiple(() =>
        {
            Assert.That(documentGenerationService.ReceivedCalls(), Is.Empty);
            Assert.That(emailSender.ReceivedCalls(), Is.Empty);
        });
    }

    [Test]
    public async Task QueueCurrentAsync_WithActiveBudget_PublishesInterimDeliveryWithoutGenerating()
    {
        await AddSettingsAsync(settings =>
        {
            settings.InterimBudgetReportsEnabled = true;
            settings.ProtectedDocumentPassword = "protected-password";
        });
        var today = DateTime.Today;
        var budget = new Budget(
            57,
            25_000m,
            25,
            new DateTime(today.Year, today.Month, 1),
            new DateTime(today.Year, today.Month, 1),
            true,
            false,
            new DateTime(today.Year, today.Month, 1),
            today.AddDays(-10),
            today.AddDays(10),
            20_000m,
            5_000m,
            4);
        var documentGenerationService = Substitute.For<IDocumentGenerationService>();
        var budgetService = Substitute.For<IBudgetService>();
        budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns([budget]);
        var queuePublisher = Substitute.For<IMessageQueuePublisher>();
        var emailSender = Substitute.For<IBudgetDocumentEmailSender>();
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(UserId);
        var service = new BudgetDocumentDeliveryService(
            _db,
            _settingsDb,
            Substitute.For<IUserExecutionContext>(),
            currentUser,
            documentGenerationService,
            budgetService,
            new BudgetDocumentDeliveryDefaults(
                25,
                new TimeOnly(8, 0),
                TimeZoneInfo.Utc),
            emailSender,
            Substitute.For<IRazorComponentRenderer>(),
            queuePublisher,
            Microsoft.Extensions.Options.Options.Create(
                new BudgetFinalizationQueueOptions { QueueName = "budget-finalization" }),
            CreateEnabledFeatureAvailability(),
            NullLogger<BudgetDocumentDeliveryService>.Instance);

        await service.QueueCurrentAsync();

        await queuePublisher.Received(1).PublishAsync(
            "budget-finalization",
            Arg.Is<BudgetFinalizationWorkItem>(item =>
                item.UserId == UserId &&
                item.BudgetId == budget.Id &&
                item.WorkType == BudgetFinalizationWorkType.InterimDocumentDelivery &&
                item.ReportThrough == today &&
                item.DocumentId == null),
            Arg.Any<CancellationToken>());
        Assert.Multiple(() =>
        {
            Assert.That(documentGenerationService.ReceivedCalls(), Is.Empty);
            Assert.That(emailSender.ReceivedCalls(), Is.Empty);
        });
    }

    [Test]
    public async Task QueueAsync_WithAvailableDocument_PublishesRequestedDeliveryWithoutGenerating()
    {
        await AddSettingsAsync(settings => settings.ProtectedDocumentPassword = "protected-password");
        var documentInfo = new GeneratedDocumentInfo(
            "budget-57",
            "Budget report",
            "25 June to 24 July",
            "budget.pdf",
            "application/pdf",
            new DateTime(2026, 6, 25),
            new DateTime(2026, 7, 24));
        var documentGenerationService = Substitute.For<IDocumentGenerationService>();
        documentGenerationService.GetAvailableDocumentsAsync(Arg.Any<CancellationToken>())
            .Returns([documentInfo]);
        var queuePublisher = Substitute.For<IMessageQueuePublisher>();
        var emailSender = Substitute.For<IBudgetDocumentEmailSender>();
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(UserId);
        var service = new BudgetDocumentDeliveryService(
            _db,
            _settingsDb,
            Substitute.For<IUserExecutionContext>(),
            currentUser,
            documentGenerationService,
            Substitute.For<IBudgetService>(),
            new BudgetDocumentDeliveryDefaults(
                25,
                new TimeOnly(8, 0),
                TimeZoneInfo.Utc),
            emailSender,
            Substitute.For<IRazorComponentRenderer>(),
            queuePublisher,
            Microsoft.Extensions.Options.Options.Create(
                new BudgetFinalizationQueueOptions { QueueName = "budget-finalization" }),
            CreateEnabledFeatureAvailability(),
            NullLogger<BudgetDocumentDeliveryService>.Instance);

        await service.QueueAsync(documentInfo.Id);

        await queuePublisher.Received(1).PublishAsync(
            "budget-finalization",
            Arg.Is<BudgetFinalizationWorkItem>(item =>
                item.UserId == UserId &&
                item.BudgetId == 0 &&
                item.WorkType == BudgetFinalizationWorkType.RequestedDocumentDelivery &&
                item.DocumentId == documentInfo.Id &&
                item.ReportThrough == null),
            Arg.Any<CancellationToken>());
        Assert.Multiple(() =>
        {
            Assert.That(
                documentGenerationService.ReceivedCalls().Count(),
                Is.EqualTo(1));
            Assert.That(emailSender.ReceivedCalls(), Is.Empty);
        });
    }

    [Test]
    public void QueueAsync_WithoutDocumentPassword_DoesNotPublish()
    {
        var documentInfo = new GeneratedDocumentInfo(
            "budget-57",
            "Budget report",
            "25 June to 24 July",
            "budget.pdf",
            "application/pdf",
            new DateTime(2026, 6, 25),
            new DateTime(2026, 7, 24));
        var documentGenerationService = Substitute.For<IDocumentGenerationService>();
        documentGenerationService.GetAvailableDocumentsAsync(Arg.Any<CancellationToken>())
            .Returns([documentInfo]);
        var queuePublisher = Substitute.For<IMessageQueuePublisher>();
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(UserId);
        var service = new BudgetDocumentDeliveryService(
            _db,
            _settingsDb,
            Substitute.For<IUserExecutionContext>(),
            currentUser,
            documentGenerationService,
            Substitute.For<IBudgetService>(),
            new BudgetDocumentDeliveryDefaults(
                25,
                new TimeOnly(8, 0),
                TimeZoneInfo.Utc),
            Substitute.For<IBudgetDocumentEmailSender>(),
            Substitute.For<IRazorComponentRenderer>(),
            queuePublisher,
            Microsoft.Extensions.Options.Options.Create(
                new BudgetFinalizationQueueOptions { QueueName = "budget-finalization" }),
            CreateEnabledFeatureAvailability(),
            NullLogger<BudgetDocumentDeliveryService>.Instance);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => service.QueueAsync(documentInfo.Id));

        Assert.That(exception!.Message, Is.EqualTo("Document password is required."));
        Assert.That(queuePublisher.ReceivedCalls(), Is.Empty);
    }

    [TestCase(FeatureNames.OnDemandDocumentEmails)]
    [TestCase(FeatureNames.BudgetBackgroundQueueProcessing)]
    [TestCase(FeatureNames.EmailQueueProcessing)]
    public void QueueAsync_WhenRequiredFeatureIsDisabled_DoesNotLoadOrPublish(
        string disabledFeature)
    {
        var documentGenerationService = Substitute.For<IDocumentGenerationService>();
        var queuePublisher = Substitute.For<IMessageQueuePublisher>();
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(UserId);
        var featureAvailability = Substitute.For<IFeatureAvailabilityService>();
        featureAvailability
            .IsEnabledAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => call.ArgAt<string>(0) != disabledFeature);
        var service = new BudgetDocumentDeliveryService(
            _db,
            _settingsDb,
            Substitute.For<IUserExecutionContext>(),
            currentUser,
            documentGenerationService,
            Substitute.For<IBudgetService>(),
            new BudgetDocumentDeliveryDefaults(
                25,
                new TimeOnly(8, 0),
                TimeZoneInfo.Utc),
            Substitute.For<IBudgetDocumentEmailSender>(),
            Substitute.For<IRazorComponentRenderer>(),
            queuePublisher,
            Microsoft.Extensions.Options.Options.Create(
                new BudgetFinalizationQueueOptions { QueueName = "budget-finalization" }),
            featureAvailability,
            NullLogger<BudgetDocumentDeliveryService>.Instance);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => service.QueueAsync("budget-57"));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Document email delivery is currently unavailable. Please try again later."));
        Assert.Multiple(() =>
        {
            Assert.That(documentGenerationService.ReceivedCalls(), Is.Empty);
            Assert.That(queuePublisher.ReceivedCalls(), Is.Empty);
        });
    }

    [Test]
    public async Task QueueCurrentAsync_WithoutActiveBudget_DoesNotPublish()
    {
        await AddSettingsAsync(settings =>
        {
            settings.InterimBudgetReportsEnabled = true;
            settings.ProtectedDocumentPassword = "protected-password";
        });
        var documentGenerationService = Substitute.For<IDocumentGenerationService>();
        var budgetService = Substitute.For<IBudgetService>();
        budgetService.GetBudgetsAsync(Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Budget>());
        var queuePublisher = Substitute.For<IMessageQueuePublisher>();
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(UserId);
        var service = new BudgetDocumentDeliveryService(
            _db,
            _settingsDb,
            Substitute.For<IUserExecutionContext>(),
            currentUser,
            documentGenerationService,
            budgetService,
            new BudgetDocumentDeliveryDefaults(
                25,
                new TimeOnly(8, 0),
                TimeZoneInfo.Utc),
            Substitute.For<IBudgetDocumentEmailSender>(),
            Substitute.For<IRazorComponentRenderer>(),
            queuePublisher,
            Microsoft.Extensions.Options.Options.Create(
                new BudgetFinalizationQueueOptions { QueueName = "budget-finalization" }),
            CreateEnabledFeatureAvailability(),
            NullLogger<BudgetDocumentDeliveryService>.Instance);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => service.QueueCurrentAsync());

        Assert.That(
            exception!.Message,
            Is.EqualTo("There is no active budget available to report on."));
        Assert.Multiple(() =>
        {
            Assert.That(documentGenerationService.ReceivedCalls(), Is.Empty);
            Assert.That(queuePublisher.ReceivedCalls(), Is.Empty);
        });
    }

    [Test]
    public void QueueCurrentAsync_WhenInterimReportsAreDisabled_DoesNotLoadBudgetOrPublish()
    {
        var documentGenerationService = Substitute.For<IDocumentGenerationService>();
        var budgetService = Substitute.For<IBudgetService>();
        var emailSender = Substitute.For<IBudgetDocumentEmailSender>();
        var queuePublisher = Substitute.For<IMessageQueuePublisher>();
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(UserId);
        var service = new BudgetDocumentDeliveryService(
            _db,
            _settingsDb,
            Substitute.For<IUserExecutionContext>(),
            currentUser,
            documentGenerationService,
            budgetService,
            new BudgetDocumentDeliveryDefaults(
                25,
                new TimeOnly(8, 0),
                TimeZoneInfo.Utc),
            emailSender,
            Substitute.For<IRazorComponentRenderer>(),
            queuePublisher,
            Microsoft.Extensions.Options.Options.Create(
                new BudgetFinalizationQueueOptions { QueueName = "budget-finalization" }),
            CreateEnabledFeatureAvailability(),
            NullLogger<BudgetDocumentDeliveryService>.Instance);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => service.QueueCurrentAsync());

        Assert.That(
            exception!.Message,
            Is.EqualTo("Enable interim budget reports in Settings before requesting a progress report."));
        Assert.Multiple(() =>
        {
            Assert.That(budgetService.ReceivedCalls(), Is.Empty);
            Assert.That(documentGenerationService.ReceivedCalls(), Is.Empty);
            Assert.That(emailSender.ReceivedCalls(), Is.Empty);
            Assert.That(queuePublisher.ReceivedCalls(), Is.Empty);
        });
    }

    private UserSettingsService CreateUserSettingsService()
    {
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(UserId);
        return new UserSettingsService(
            _db,
            _settingsDb,
            currentUser,
            new EphemeralDataProtectionProvider(),
            Substitute.For<IVerificationCodeService>(),
            Substitute.For<IAuthNotificationService>(),
            Substitute.For<IStoredDocumentPasswordRotationService>(),
            Microsoft.Extensions.Options.Options.Create(new AuthenticationOptions
            {
                PasswordResetCodeMinutes = 10
            }));
    }

    private static IFeatureAvailabilityService CreateEnabledFeatureAvailability()
    {
        var featureAvailability = Substitute.For<IFeatureAvailabilityService>();
        featureAvailability
            .IsEnabledAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(true);
        return featureAvailability;
    }

    private async Task AddSettingsAsync(Action<UserSettings> configure)
    {
        var settings = new UserSettings { UserId = UserId };
        configure(settings);
        _settingsDb.UserSettings.Add(settings);
        await _settingsDb.SaveChangesAsync();
        _settingsDb.ChangeTracker.Clear();
    }
}
