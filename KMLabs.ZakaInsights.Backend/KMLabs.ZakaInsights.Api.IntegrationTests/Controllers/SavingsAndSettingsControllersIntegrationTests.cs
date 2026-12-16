using System.Net;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.DTOs.Savings;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Domain.Settings;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

[TestFixture]
[NonParallelizable]
internal sealed class SavingsControllerIntegrationTests : AuthenticatedIntegrationTestBase
{
    private static readonly SavingsTarget Target = new(
        12,
        7,
        "SAVE-001",
        "Rainy day",
        "Emergency fund",
        30_000m,
        12_500m,
        new DateTime(2026, 1, 2, 9, 0, 0, DateTimeKind.Utc),
        new DateTime(2026, 12, 31));

    private static readonly SavingsGoal Goal = new(
        7,
        "SAVE-001",
        "Rainy day",
        "Financial buffer",
        "Active",
        50_000m,
        18_250m,
        10_000m,
        null,
        8_250m,
        true,
        new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc),
        null,
        new DateTime(2026, 1, 1),
        new DateTime(2026, 12, 31),
        [Target]);

    [SetUp]
    public void ConfigureSavings()
    {
        Factory.SavingsService.GetSavingsAccountsAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new SavingsAccountInfo(
                    "discovery",
                    "SAVE-001",
                    "Savings",
                    "Rainy day",
                    "Rainy day (SAVE-001)",
                    18_250m)
            ]);
        Factory.SavingsService.GetContributionsAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new SavingsContribution(
                    "SAVE-001",
                    "Rainy day",
                    new DateTime(2026, 7, 15),
                    2_500m)
            ]);
        Factory.SavingsService.GetGoalsAsync(Arg.Any<CancellationToken>()).Returns([Goal]);
        Factory.SavingsService.GetTargetsAsync(Arg.Any<CancellationToken>()).Returns([Target]);
        Factory.SavingsService.CreateGoalAsync(
                Arg.Any<CreateSavingsGoalRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(Goal);
        Factory.SavingsService.UpdateGoalAsync(
                Arg.Any<int>(),
                Arg.Any<UpdateSavingsGoalRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(Goal);
        Factory.SavingsService.CreateTargetAsync(
                Arg.Any<CreateSavingsTargetRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(Target);
        Factory.SavingsService.UpdateTargetAsync(
                Arg.Any<int>(),
                Arg.Any<UpdateSavingsTargetRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(Target);
        Factory.SavingsService.DeleteTargetAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        Factory.SavingsService.CommitAllocationAsync(
                Arg.Any<int>(),
                Arg.Any<CommitSavingsAllocationRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(Goal with { SavedAmount = 20_000m, AllocationBudget = 0m });
        Factory.SavingsService.CloseGoalAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Goal with
            {
                Status = "Completed",
                ClosingBalance = 50_000m,
                CompletedAtUtc = new DateTime(2026, 7, 26, 10, 0, 0, DateTimeKind.Utc)
            });
    }

    [TestCase("GET", "/api/savings/accounts")]
    [TestCase("GET", "/api/savings/contributions")]
    [TestCase("GET", "/api/savings/goals")]
    [TestCase("POST", "/api/savings/goals")]
    [TestCase("PUT", "/api/savings/goals/7")]
    [TestCase("GET", "/api/savings/targets")]
    [TestCase("POST", "/api/savings/targets")]
    [TestCase("PUT", "/api/savings/targets/12")]
    [TestCase("DELETE", "/api/savings/targets/12")]
    [TestCase("POST", "/api/savings/goals/7/allocation-commits")]
    [TestCase("POST", "/api/savings/goals/7/close")]
    public async Task Endpoint_WithoutAccessToken_ReturnsUnauthorized(string method, string path)
    {
        var response = await Client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task GetAccounts_ReturnsCompleteAccountValues()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/savings/accounts");
        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var account = (await ReadAsync<IReadOnlyList<SavingsAccountInfo>>(response)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(account.Provider, Is.EqualTo("discovery"));
            Assert.That(account.AccountNumber, Is.EqualTo("SAVE-001"));
            Assert.That(account.AccountName, Is.EqualTo("Rainy day"));
            Assert.That(account.CurrentBalance, Is.EqualTo(18_250m));
        });
    }

    [Test]
    public async Task GetContributions_ReturnsExactContributionData()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/savings/contributions");
        var response = await Client.SendAsync(request);

        var contribution = (await ReadAsync<IReadOnlyList<SavingsContribution>>(response)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(contribution.AccountNumber, Is.EqualTo("SAVE-001"));
            Assert.That(contribution.Date, Is.EqualTo(new DateTime(2026, 7, 15)));
            Assert.That(contribution.Amount, Is.EqualTo(2_500m));
        });
    }

    [Test]
    public async Task GetGoals_ReturnsGoalProgressAndNestedTargets()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/savings/goals");
        var response = await Client.SendAsync(request);

        var goal = (await ReadAsync<IReadOnlyList<SavingsGoal>>(response)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(goal.TargetAmount, Is.EqualTo(50_000m));
            Assert.That(goal.SavedAmount, Is.EqualTo(18_250m));
            Assert.That(goal.OpeningBalance, Is.EqualTo(10_000m));
            Assert.That(goal.AllocationBudget, Is.EqualTo(8_250m));
            Assert.That(goal.AutoCommitAllocations, Is.True);
            Assert.That(goal.Targets.Single().TargetAmount, Is.EqualTo(30_000m));
            Assert.That(goal.Targets.Single().SavedAmount, Is.EqualTo(12_500m));
        });
    }

    [Test]
    public async Task CreateGoal_ForwardsAllFieldsAndReturnsGoal()
    {
        var input = new CreateSavingsGoalRequest(
            "SAVE-001",
            "Financial buffer",
            50_000m,
            new DateTime(2026, 1, 1),
            new DateTime(2026, 12, 31));
        using var request = AuthorizedRequest(HttpMethod.Post, "/api/savings/goals", input);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await ReadAsync<SavingsGoal>(response)).Data!.Id, Is.EqualTo(7));
        await Factory.SavingsService.Received(1).CreateGoalAsync(
            Arg.Is<CreateSavingsGoalRequest>(value => value == input),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task CreateGoal_WhenServiceRejectsOverlappingPeriod_ReturnsBadRequest()
    {
        Factory.SavingsService.CreateGoalAsync(
                Arg.Any<CreateSavingsGoalRequest>(),
                Arg.Any<CancellationToken>())
            .Returns<SavingsGoal>(_ => throw new InvalidOperationException("Savings goal period overlaps existing active goal \"Financial buffer\" for this account. Choose a different start or due month."));
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/savings/goals",
            new CreateSavingsGoalRequest(
                "SAVE-001",
                "Other",
                10_000m,
                new DateTime(2026, 4, 1),
                new DateTime(2026, 9, 30)));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Savings goal period overlaps existing active goal \"Financial buffer\" for this account. Choose a different start or due month."));
    }

    [Test]
    public async Task UpdateGoal_ForwardsAllFieldsAndReturnsGoal()
    {
        var input = new UpdateSavingsGoalRequest(
            "Updated reserve",
            60_000m,
            new DateTime(2026, 3, 14),
            new DateTime(2026, 11, 6));
        using var request = AuthorizedRequest(HttpMethod.Put, "/api/savings/goals/7", input);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await ReadAsync<SavingsGoal>(response)).Data!.Id, Is.EqualTo(7));
        await Factory.SavingsService.Received(1).UpdateGoalAsync(
            7,
            Arg.Is<UpdateSavingsGoalRequest>(value => value == input),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetTargets_ReturnsTargetProgress()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/savings/targets");
        var response = await Client.SendAsync(request);

        var target = (await ReadAsync<IReadOnlyList<SavingsTarget>>(response)).Data!.Single();
        Assert.Multiple(() =>
        {
            Assert.That(target.Id, Is.EqualTo(12));
            Assert.That(target.GoalId, Is.EqualTo(7));
            Assert.That(target.TargetAmount, Is.EqualTo(30_000m));
            Assert.That(target.SavedAmount, Is.EqualTo(12_500m));
        });
    }

    [Test]
    public async Task CreateAndUpdateTarget_ForwardCompleteRequests()
    {
        var create = new CreateSavingsTargetRequest(
            "SAVE-001",
            7,
            "Emergency fund",
            30_000m,
            new DateTime(2026, 12, 31),
            true);
        using var createRequest = AuthorizedRequest(HttpMethod.Post, "/api/savings/targets", create);
        var createResponse = await Client.SendAsync(createRequest);
        Assert.That(createResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await Factory.SavingsService.Received(1).CreateTargetAsync(
            Arg.Is<CreateSavingsTargetRequest>(value => value == create),
            Arg.Any<CancellationToken>());

        var update = new UpdateSavingsTargetRequest(
            "SAVE-001",
            "Emergency reserve",
            35_000m,
            new DateTime(2027, 2, 1));
        using var updateRequest = AuthorizedRequest(HttpMethod.Put, "/api/savings/targets/12", update);
        var updateResponse = await Client.SendAsync(updateRequest);
        Assert.That(updateResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await Factory.SavingsService.Received(1).UpdateTargetAsync(
            12,
            Arg.Is<UpdateSavingsTargetRequest>(value => value == update),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task TargetMutationFailures_ReturnBadRequestContracts()
    {
        Factory.SavingsService.CreateTargetAsync(
                Arg.Any<CreateSavingsTargetRequest>(),
                Arg.Any<CancellationToken>())
            .Returns<SavingsTarget>(_ => throw new InvalidOperationException("Target amount exceeds the goal."));
        using var createRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/savings/targets",
            new CreateSavingsTargetRequest("SAVE-001", 7, "Too much", 99_000m, new DateTime(2027, 1, 1)));
        var createResponse = await Client.SendAsync(createRequest);
        Assert.That(createResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(createResponse)).Message,
            Is.EqualTo("Target amount exceeds the goal."));

        Factory.SavingsService.UpdateTargetAsync(
                12,
                Arg.Any<UpdateSavingsTargetRequest>(),
                Arg.Any<CancellationToken>())
            .Returns<SavingsTarget>(_ => throw new InvalidOperationException("Target is locked."));
        using var updateRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/savings/targets/12",
            new UpdateSavingsTargetRequest("SAVE-001", "Locked", 1m, new DateTime(2027, 1, 1)));
        var updateResponse = await Client.SendAsync(updateRequest);
        Assert.That(updateResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await ReadAsync<object>(updateResponse)).Message, Is.EqualTo("Target is locked."));
    }

    [Test]
    public async Task DeleteTarget_ForwardsIdentifierAndHandlesLockedTarget()
    {
        using var request = AuthorizedRequest(HttpMethod.Delete, "/api/savings/targets/12");
        var response = await Client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await Factory.SavingsService.Received(1).DeleteTargetAsync(12, Arg.Any<CancellationToken>());

        Factory.SavingsService.DeleteTargetAsync(13, Arg.Any<CancellationToken>())
            .Returns(_ => throw new InvalidOperationException("Target has committed allocations."));
        using var failedRequest = AuthorizedRequest(HttpMethod.Delete, "/api/savings/targets/13");
        var failedResponse = await Client.SendAsync(failedRequest);
        Assert.That(failedResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(failedResponse)).Message,
            Is.EqualTo("Target has committed allocations."));
    }

    [Test]
    public async Task CommitAllocation_ForwardsManualAllocationsAndReturnsUpdatedAmounts()
    {
        var input = new CommitSavingsAllocationRequest(
            false,
            true,
            [new SavingsTargetAllocation(12, 7_500m)]);
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/savings/goals/7/allocation-commits",
            input);

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var goal = (await ReadAsync<SavingsGoal>(response)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(goal.SavedAmount, Is.EqualTo(20_000m));
            Assert.That(goal.AllocationBudget, Is.Zero);
        });
        await Factory.SavingsService.Received(1).CommitAllocationAsync(
            7,
            Arg.Is<CommitSavingsAllocationRequest>(value =>
                value.UseAutomaticAllocation == false &&
                value.AutoCommitAllocations &&
                value.Allocations.SequenceEqual(input.Allocations)),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task CommitAllocation_WhenAmountsAreInvalid_ReturnsBadRequest()
    {
        Factory.SavingsService.CommitAllocationAsync(
                Arg.Any<int>(),
                Arg.Any<CommitSavingsAllocationRequest>(),
                Arg.Any<CancellationToken>())
            .Returns<SavingsGoal>(_ => throw new InvalidOperationException("Allocations exceed available savings."));
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/savings/goals/7/allocation-commits",
            new CommitSavingsAllocationRequest(false, false, [new SavingsTargetAllocation(12, 99_000m)]));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Allocations exceed available savings."));
    }

    [Test]
    public async Task CloseGoal_ReturnsClosedStateAndHandlesIncompleteGoal()
    {
        using var request = AuthorizedRequest(HttpMethod.Post, "/api/savings/goals/7/close");
        var response = await Client.SendAsync(request);
        var closed = (await ReadAsync<SavingsGoal>(response)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(closed.Status, Is.EqualTo("Completed"));
            Assert.That(closed.ClosingBalance, Is.EqualTo(50_000m));
            Assert.That(closed.CompletedAtUtc, Is.Not.Null);
        });

        Factory.SavingsService.CloseGoalAsync(8, Arg.Any<CancellationToken>())
            .Returns<SavingsGoal>(_ => throw new InvalidOperationException("The goal target has not been met."));
        using var failedRequest = AuthorizedRequest(HttpMethod.Post, "/api/savings/goals/8/close");
        var failedResponse = await Client.SendAsync(failedRequest);
        Assert.That(failedResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(failedResponse)).Message,
            Is.EqualTo("The goal target has not been met."));
    }
}

[TestFixture]
[NonParallelizable]
internal sealed class SettingsControllerIntegrationTests : AuthenticatedIntegrationTestBase
{
    private static readonly FinancialSettings Financial = new(
        true,
        false,
        SpendingAnalysisPeriod.ThreeMonths,
        new BudgetReportContentSettings(
            includeBudgets: true,
            includeIncomeBreakdown: false,
            includeTransactionsBreakdown: true,
            includeAiInsights: true),
        SavingsContributionPeriod.ThreeMonths);
    private static readonly NotificationSettings Notifications = new(
        true,
        false,
        true,
        false);
    private static readonly BudgetDocumentDeliverySettings Delivery = new(
        false,
        26,
        new TimeOnly(8, 30),
        25,
        new TimeOnly(8, 0),
        "Africa/Johannesburg",
        true);
    private static readonly PaySlipUploadReminderSettings Reminders = new(
        true,
        23,
        new TimeOnly(9, 15),
        2,
        3,
        22,
        new TimeOnly(9, 0),
        3,
        2,
        "Africa/Johannesburg");

    [SetUp]
    public void ConfigureSettings()
    {
        Factory.ChatHistoryService.PersistentStorageEnabled.Returns(true);
        Factory.UserSettingsService
            .GetChatHistoryRetentionPeriodAsync(Arg.Any<CancellationToken>())
            .Returns(ChatHistoryRetentionPeriod.OneWeek);
        Factory.UserSettingsService
            .IsFinancialAdvisorEnabledAsync(Arg.Any<CancellationToken>())
            .Returns(true);
        Factory.UserSettingsService
            .IsExternalResearchEnabledAsync(Arg.Any<CancellationToken>())
            .Returns(true);
        Factory.UserSettingsService
            .UpdateChatHistoryRetentionPeriodAsync(
                Arg.Any<ChatHistoryRetentionPeriod>(),
                Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<ChatHistoryRetentionPeriod>());
        Factory.UserSettingsService
            .UpdateFinancialAdvisorEnabledAsync(
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<bool>());
        Factory.UserSettingsService
            .UpdateExternalResearchEnabledAsync(
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<bool>());
        Factory.UserSettingsService.GetFinancialSettingsAsync(Arg.Any<CancellationToken>())
            .Returns(Financial);
        Factory.UserSettingsService.UpdateFinancialSettingsAsync(
                Arg.Any<FinancialSettings>(),
                Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<FinancialSettings>());
        Factory.UserSettingsService.GetNotificationSettingsAsync(Arg.Any<CancellationToken>())
            .Returns(Notifications);
        Factory.UserSettingsService.UpdateNotificationSettingsAsync(
                Arg.Any<UpdateNotificationSettingsRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var request = call.Arg<UpdateNotificationSettingsRequest>();
                return new NotificationSettings(
                    request.PaySlipUploadRemindersEnabled,
                    request.BudgetPeriodUpdatesEnabled,
                    request.BudgetFinalizationUpdatesEnabled,
                    request.GeneratedReportEmailsEnabled);
            });
        Factory.BudgetDocumentDeliverySettingsService.GetAsync(Arg.Any<CancellationToken>())
            .Returns(Delivery);
        Factory.BudgetDocumentDeliverySettingsService.UpdateAsync(
                Arg.Any<UpdateBudgetDocumentDeliverySettings>(),
                Arg.Any<CancellationToken>())
            .Returns(Delivery);
        Factory.PaySlipUploadReminderSettingsService.GetAsync(Arg.Any<CancellationToken>())
            .Returns(Reminders);
        Factory.PaySlipUploadReminderSettingsService.UpdateAsync(
                Arg.Any<UpdatePaySlipUploadReminderSettings>(),
                Arg.Any<CancellationToken>())
            .Returns(Reminders);
        Factory.UserSettingsService.GetDocumentPasswordStatusAsync(Arg.Any<CancellationToken>())
            .Returns(new DocumentPasswordStatus(true));
        Factory.UserSettingsService.UpdateDocumentPasswordAsync(
                Arg.Any<UpdateDocumentPasswordRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(new DocumentPasswordStatus(true));
        Factory.UserSettingsService.RequestDocumentPasswordResetCodeAsync(Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
    }

    [TestCase("GET", "/api/settings/ai/permissions")]
    [TestCase("PUT", "/api/settings/ai/permissions")]
    [TestCase("GET", "/api/settings/ai/context")]
    [TestCase("PUT", "/api/settings/ai/context")]
    [TestCase("GET", "/api/settings/ai/dictation")]
    [TestCase("PUT", "/api/settings/ai/dictation")]
    [TestCase("GET", "/api/settings/ai/follow-up")]
    [TestCase("PUT", "/api/settings/ai/follow-up")]
    [TestCase("GET", "/api/settings/ai/opening")]
    [TestCase("PUT", "/api/settings/ai/opening")]
    [TestCase("GET", "/api/settings/financial")]
    [TestCase("PUT", "/api/settings/financial")]
    [TestCase("GET", "/api/settings/notifications")]
    [TestCase("PUT", "/api/settings/notifications")]
    [TestCase("GET", "/api/settings/budget-document-delivery")]
    [TestCase("PUT", "/api/settings/budget-document-delivery")]
    [TestCase("GET", "/api/settings/payslip-upload-reminders")]
    [TestCase("PUT", "/api/settings/payslip-upload-reminders")]
    [TestCase("GET", "/api/settings/document-password")]
    [TestCase("PUT", "/api/settings/document-password")]
    [TestCase("POST", "/api/settings/document-password/reset-code")]
    [TestCase("GET", "/api/settings/ai")]
    [TestCase("PUT", "/api/settings/ai")]
    public async Task Endpoint_WithoutAccessToken_ReturnsUnauthorized(string method, string path)
    {
        var response = await Client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task AiSettings_Get_ReturnsEveryAiPreference()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/settings/ai");

        var response = await Client.SendAsync(request);
        var result = (await ReadAsync<AiSettings>(response)).Data;

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.PersistentChatHistoryEnabled, Is.True);
            Assert.That(
                result.ChatHistoryRetentionPeriod,
                Is.EqualTo(ChatHistoryRetentionPeriod.OneWeek));
            Assert.That(result.FinancialAdvisorEnabled, Is.True);
            Assert.That(result.ExternalResearchEnabled, Is.True);
        });
    }

    [Test]
    public async Task AiSettings_Update_StoresRetentionAndDeletesExpiredHistory()
    {
        var update = new UpdateAiSettingsRequest(
            ChatHistoryRetentionPeriod.TwentyFourHours,
            false,
            false);
        using var request = AuthorizedRequest(HttpMethod.Put, "/api/settings/ai", update);

        var response = await Client.SendAsync(request);
        var result = (await ReadAsync<AiSettings>(response)).Data;

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(result, Is.Not.Null);
            Assert.That(
                result!.ChatHistoryRetentionPeriod,
                Is.EqualTo(ChatHistoryRetentionPeriod.TwentyFourHours));
            Assert.That(result.FinancialAdvisorEnabled, Is.False);
            Assert.That(result.ExternalResearchEnabled, Is.False);
        });
        _ = Factory.UserSettingsService.Received(1)
            .UpdateChatHistoryRetentionPeriodAsync(
                ChatHistoryRetentionPeriod.TwentyFourHours,
                Arg.Any<CancellationToken>());
        _ = Factory.UserSettingsService.Received(1)
            .UpdateFinancialAdvisorEnabledAsync(
                false,
                Arg.Any<CancellationToken>());
        _ = Factory.UserSettingsService.Received(1)
            .UpdateExternalResearchEnabledAsync(
                false,
                Arg.Any<CancellationToken>());
        _ = Factory.ChatHistoryService.Received(1)
            .DeleteExpiredAsync(
                Arg.Any<string>(),
                ChatHistoryRetentionPeriod.TwentyFourHours,
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AiSettings_Update_WhenPersistentHistoryIsDisabled_UpdatesOptionalCapabilitiesOnly()
    {
        Factory.ChatHistoryService.PersistentStorageEnabled.Returns(false);
        var update = new UpdateAiSettingsRequest(
            ChatHistoryRetentionPeriod.OneMonth,
            true,
            true);
        using var request = AuthorizedRequest(HttpMethod.Put, "/api/settings/ai", update);

        var response = await Client.SendAsync(request);
        var result = (await ReadAsync<AiSettings>(response)).Data;

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.PersistentChatHistoryEnabled, Is.False);
            Assert.That(result.ChatHistoryRetentionPeriod, Is.EqualTo(ChatHistoryRetentionPeriod.OneWeek));
            Assert.That(result.FinancialAdvisorEnabled, Is.True);
            Assert.That(result.ExternalResearchEnabled, Is.True);
        });
        _ = Factory.UserSettingsService.Received(1)
            .UpdateFinancialAdvisorEnabledAsync(
                true,
                Arg.Any<CancellationToken>());
        _ = Factory.UserSettingsService.Received(1)
            .UpdateExternalResearchEnabledAsync(
                true,
                Arg.Any<CancellationToken>());
        _ = Factory.UserSettingsService.DidNotReceive()
            .UpdateChatHistoryRetentionPeriodAsync(
                Arg.Any<ChatHistoryRetentionPeriod>(),
                Arg.Any<CancellationToken>());
        _ = Factory.ChatHistoryService.DidNotReceive()
            .DeleteExpiredAsync(
                Arg.Any<string>(),
                Arg.Any<ChatHistoryRetentionPeriod>(),
                Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task FinancialSettings_GetAndUpdate_PreserveAllFinancialPreferences()
    {
        using var getRequest = AuthorizedRequest(HttpMethod.Get, "/api/settings/financial");
        var getResponse = await Client.SendAsync(getRequest);
        Assert.That((await ReadAsync<FinancialSettings>(getResponse)).Data, Is.EqualTo(Financial));

        var update = new FinancialSettings(
            false,
            true,
            SpendingAnalysisPeriod.SixMonths,
            new BudgetReportContentSettings(
                includeBudgets: true,
                includeIncomeBreakdown: true,
                includeTransactionsBreakdown: false,
                includeSavingsBreakdown: false,
                includeBenefits: false),
            SavingsContributionPeriod.SixMonths,
            interimBudgetReportsEnabled: true);
        using var updateRequest = AuthorizedRequest(HttpMethod.Put, "/api/settings/financial", update);
        var updateResponse = await Client.SendAsync(updateRequest);
        Assert.That((await ReadAsync<FinancialSettings>(updateResponse)).Data, Is.EqualTo(update));
        await Factory.UserSettingsService.Received(1).UpdateFinancialSettingsAsync(
            update,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task FinancialSettings_UpdateWithInvalidSpendingAnalysisPeriod_ReturnsBadRequest()
    {
        var update = new FinancialSettings(false, true, (SpendingAnalysisPeriod)99);
        Factory.UserSettingsService.UpdateFinancialSettingsAsync(
                update,
                Arg.Any<CancellationToken>())
            .Returns<FinancialSettings>(_ => throw new InvalidOperationException(
                "Select a valid spending analysis period."));

        using var request = AuthorizedRequest(HttpMethod.Put, "/api/settings/financial", update);
        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Select a valid spending analysis period."));
    }

    [Test]
    public async Task FinancialSettings_UpdateWithInvalidSavingsContributionPeriod_ReturnsBadRequest()
    {
        var update = new FinancialSettings(
            false,
            true,
            SpendingAnalysisPeriod.PreviousMonth,
            savingsContributionPeriod: (SavingsContributionPeriod)99);
        Factory.UserSettingsService.UpdateFinancialSettingsAsync(
                update,
                Arg.Any<CancellationToken>())
            .Returns<FinancialSettings>(_ => throw new InvalidOperationException(
                "Select a valid savings contribution period."));

        using var request = AuthorizedRequest(HttpMethod.Put, "/api/settings/financial", update);
        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Select a valid savings contribution period."));
    }

    [Test]
    public async Task FinancialSettings_UpdateWithBudgetsDisabled_ReturnsBadRequest()
    {
        var update = new FinancialSettings(
            true,
            true,
            SpendingAnalysisPeriod.PreviousMonth,
            new BudgetReportContentSettings(includeBudgets: false));
        Factory.UserSettingsService.UpdateFinancialSettingsAsync(
                update,
                Arg.Any<CancellationToken>())
            .Returns<FinancialSettings>(_ => throw new InvalidOperationException(
                "Budgets must be included in generated reports."));

        using var request = AuthorizedRequest(HttpMethod.Put, "/api/settings/financial", update);
        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Budgets must be included in generated reports."));
    }

    [Test]
    public async Task NotificationSettings_GetAndUpdate_PreserveEveryOptionalEmailPreference()
    {
        using var getRequest = AuthorizedRequest(HttpMethod.Get, "/api/settings/notifications");
        var getResponse = await Client.SendAsync(getRequest);
        Assert.That(
            (await ReadAsync<NotificationSettings>(getResponse)).Data,
            Is.EqualTo(Notifications));

        var update = new UpdateNotificationSettingsRequest(false, true, false, true);
        using var updateRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/settings/notifications",
            update);
        var updateResponse = await Client.SendAsync(updateRequest);
        var saved = (await ReadAsync<NotificationSettings>(updateResponse)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(saved.PaySlipUploadRemindersEnabled, Is.False);
            Assert.That(saved.BudgetPeriodUpdatesEnabled, Is.True);
            Assert.That(saved.BudgetFinalizationUpdatesEnabled, Is.False);
            Assert.That(saved.GeneratedReportEmailsEnabled, Is.True);
        });
        await Factory.UserSettingsService.Received(1).UpdateNotificationSettingsAsync(
            Arg.Is<UpdateNotificationSettingsRequest>(value => value == update),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task BudgetDeliverySettings_GetAndUpdate_ReturnCompleteSchedule()
    {
        using var getRequest = AuthorizedRequest(
            HttpMethod.Get,
            "/api/settings/budget-document-delivery");
        var getResponse = await Client.SendAsync(getRequest);
        Assert.That((await ReadAsync<BudgetDocumentDeliverySettings>(getResponse)).Data, Is.EqualTo(Delivery));

        var update = new UpdateBudgetDocumentDeliverySettings(
            false,
            26,
            new TimeOnly(8, 30));
        using var updateRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/settings/budget-document-delivery",
            update);
        var updateResponse = await Client.SendAsync(updateRequest);
        var saved = (await ReadAsync<BudgetDocumentDeliverySettings>(updateResponse)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(saved.DayOfMonth, Is.EqualTo(26));
            Assert.That(saved.RunAt, Is.EqualTo(new TimeOnly(8, 30)));
            Assert.That(saved.TimeZoneId, Is.EqualTo("Africa/Johannesburg"));
            Assert.That(saved.CurrentReportWillBeResent, Is.True);
        });
        await Factory.BudgetDocumentDeliverySettingsService.Received(1).UpdateAsync(
            update,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task BudgetDeliverySettings_WhenInvalid_ReturnBadRequest()
    {
        Factory.BudgetDocumentDeliverySettingsService.UpdateAsync(
                Arg.Any<UpdateBudgetDocumentDeliverySettings>(),
                Arg.Any<CancellationToken>())
            .Returns<BudgetDocumentDeliverySettings>(
                _ => throw new InvalidOperationException("Delivery day must be between 1 and 28."));
        using var request = AuthorizedRequest(
            HttpMethod.Put,
            "/api/settings/budget-document-delivery",
            new UpdateBudgetDocumentDeliverySettings(
                false,
                31,
                new TimeOnly(8, 0)));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Delivery day must be between 1 and 28."));
    }

    [Test]
    public async Task PaySlipReminderSettings_GetAndUpdate_ReturnCompleteSchedule()
    {
        using var getRequest = AuthorizedRequest(
            HttpMethod.Get,
            "/api/settings/payslip-upload-reminders");
        var getResponse = await Client.SendAsync(getRequest);
        Assert.That((await ReadAsync<PaySlipUploadReminderSettings>(getResponse)).Data, Is.EqualTo(Reminders));

        var update = new UpdatePaySlipUploadReminderSettings(
            true,
            23,
            new TimeOnly(9, 15),
            2,
            3);
        using var updateRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/settings/payslip-upload-reminders",
            update);
        var updateResponse = await Client.SendAsync(updateRequest);
        var saved = (await ReadAsync<PaySlipUploadReminderSettings>(updateResponse)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(saved.Enabled, Is.True);
            Assert.That(saved.DayOfMonth, Is.EqualTo(23));
            Assert.That(saved.FrequencyDays, Is.EqualTo(2));
            Assert.That(saved.MaxTimes, Is.EqualTo(3));
            Assert.That(saved.TimeZoneId, Is.EqualTo("Africa/Johannesburg"));
        });
    }

    [Test]
    public async Task PaySlipReminderSettings_WhenInvalid_ReturnBadRequest()
    {
        Factory.PaySlipUploadReminderSettingsService.UpdateAsync(
                Arg.Any<UpdatePaySlipUploadReminderSettings>(),
                Arg.Any<CancellationToken>())
            .Returns<PaySlipUploadReminderSettings>(
                _ => throw new InvalidOperationException("Reminder frequency is invalid."));
        using var request = AuthorizedRequest(
            HttpMethod.Put,
            "/api/settings/payslip-upload-reminders",
            new UpdatePaySlipUploadReminderSettings(true, 20, new TimeOnly(9, 0), 0, 2));

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Reminder frequency is invalid."));
    }

    [Test]
    public async Task DocumentPassword_GetUpdateAndResetCode_UseExpectedContracts()
    {
        using var getRequest = AuthorizedRequest(HttpMethod.Get, "/api/settings/document-password");
        var getResponse = await Client.SendAsync(getRequest);
        Assert.That((await ReadAsync<DocumentPasswordStatus>(getResponse)).Data!.IsSet, Is.True);

        var update = new UpdateDocumentPasswordRequest
        {
            CurrentPasswordOrOtp = "123456",
            Password = "DocumentPass123!",
            ConfirmPassword = "DocumentPass123!",
            ReprotectExistingDocuments = true
        };
        using var updateRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/settings/document-password",
            update);
        var updateResponse = await Client.SendAsync(updateRequest);
        Assert.That((await ReadAsync<DocumentPasswordStatus>(updateResponse)).Data!.IsSet, Is.True);
        await Factory.UserSettingsService.Received(1).UpdateDocumentPasswordAsync(
            Arg.Is<UpdateDocumentPasswordRequest>(value =>
                value.CurrentPasswordOrOtp == "123456" &&
                value.Password == "DocumentPass123!" &&
                value.ReprotectExistingDocuments),
            Arg.Any<CancellationToken>());

        using var resetRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/settings/document-password/reset-code");
        var resetResponse = await Client.SendAsync(resetRequest);
        Assert.That((await ReadAsync<bool>(resetResponse)).Data, Is.True);
        await Factory.UserSettingsService.Received(1)
            .RequestDocumentPasswordResetCodeAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task UpdateDocumentPassword_WithInvalidModel_ReturnsValidationBeforeService()
    {
        using var request = AuthorizedRequest(
            HttpMethod.Put,
            "/api/settings/document-password",
            new UpdateDocumentPasswordRequest
            {
                Password = "short",
                ConfirmPassword = "different"
            });

        var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var body = await ReadAsync<Dictionary<string, string[]>>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Data!.Keys, Does.Contain(nameof(UpdateDocumentPasswordRequest.Password)));
            Assert.That(body.Data.Keys, Does.Contain(nameof(UpdateDocumentPasswordRequest.ConfirmPassword)));
        });
        await Factory.UserSettingsService.DidNotReceiveWithAnyArgs()
            .UpdateDocumentPasswordAsync(default!, default);
    }

    [Test]
    public async Task DocumentPasswordOperations_WhenRejected_ReturnBadRequest()
    {
        Factory.UserSettingsService.UpdateDocumentPasswordAsync(
                Arg.Any<UpdateDocumentPasswordRequest>(),
                Arg.Any<CancellationToken>())
            .Returns<DocumentPasswordStatus>(
                _ => throw new InvalidOperationException("The current password or code is invalid."));
        using var updateRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/settings/document-password",
            new UpdateDocumentPasswordRequest
            {
                Password = "DocumentPass123!",
                ConfirmPassword = "DocumentPass123!"
            });
        var updateResponse = await Client.SendAsync(updateRequest);
        Assert.That(updateResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(updateResponse)).Message,
            Is.EqualTo("The current password or code is invalid."));

        Factory.UserSettingsService
            .RequestDocumentPasswordResetCodeAsync(Arg.Any<CancellationToken>())
            .Returns(_ => throw new InvalidOperationException("An email/password account is required."));
        using var resetRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/settings/document-password/reset-code");
        var resetResponse = await Client.SendAsync(resetRequest);
        Assert.That(resetResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(resetResponse)).Message,
            Is.EqualTo("An email/password account is required."));
    }

    [TestCase(null, "default")]
    [TestCase(false, "new")]
    [TestCase(true, "last")]
    public async Task OpeningPreference_Get_ReturnsSavedModeAndHistoryAvailability(bool? saved, string mode)
    {
        Factory.UserSettingsService.GetOpenLastChatAsync(Arg.Any<CancellationToken>()).Returns(saved);
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/settings/ai/opening");
        using var response = await Client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var data = (await ReadAsync<ChatOpeningSettings>(response)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(data.Mode, Is.EqualTo(mode));
            Assert.That(data.PersistentHistoryEnabled, Is.True);
        });
    }

    [TestCase(false, FinancialChatFollowUpSettings.Queue)]
    [TestCase(true, FinancialChatFollowUpSettings.Immediate)]
    public async Task FollowUpPreference_Get_ReturnsOwnedSavedMode(bool saved, string mode)
    {
        Factory.UserSettingsService.IsFinancialChatInterruptOnFollowUpEnabledAsync(Arg.Any<CancellationToken>()).Returns(saved);
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/settings/ai/follow-up");
        using var response = await Client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await ReadAsync<FinancialChatFollowUpSettings>(response)).Data?.Mode, Is.EqualTo(mode));
    }

    [TestCase(FinancialChatFollowUpSettings.Queue, false)]
    [TestCase(FinancialChatFollowUpSettings.Immediate, true)]
    [TestCase("unknown", null)]
    public async Task FollowUpPreference_Update_ValidatesBeforeSaving(string mode, bool? interrupt)
    {
        using var request = AuthorizedRequest(HttpMethod.Put, "/api/settings/ai/follow-up", new FinancialChatFollowUpSettings(mode));
        using var response = await Client.SendAsync(request);
        if (interrupt is { } expected)
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await ReadAsync<FinancialChatFollowUpSettings>(response)).Data?.Mode, Is.EqualTo(mode));
            await Factory.UserSettingsService.Received(1)
                .UpdateFinancialChatInterruptOnFollowUpAsync(expected, Arg.Any<CancellationToken>());
        }
        else
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            await Factory.UserSettingsService.DidNotReceive()
                .UpdateFinancialChatInterruptOnFollowUpAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>());
        }
    }

    [TestCase("new", false)]
    [TestCase("last", true)]
    [TestCase("default", null)]
    [TestCase("unknown", null)]
    public async Task OpeningPreference_Update_AcceptsOnlyExplicitModes(string mode, bool? selected)
    {
        using var request = AuthorizedRequest(HttpMethod.Put, "/api/settings/ai/opening",
            new UpdateChatOpeningSettingsRequest { Mode = mode });
        using var response = await Client.SendAsync(request);
        if (selected is { } expected)
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await ReadAsync<ChatOpeningSettings>(response)).Data?.Mode, Is.EqualTo(mode));
            await Factory.UserSettingsService.Received(1).UpdateOpenLastChatAsync(expected, Arg.Any<CancellationToken>());
        }
        else
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            await Factory.UserSettingsService.DidNotReceive().UpdateOpenLastChatAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>());
        }
    }

    [TestCase(false, false, "review")]
    [TestCase(true, true, "send")]
    public async Task DictationPreference_Get_ReportsAvailabilityAndSavedMode(bool available, bool saved, string mode)
    {
        Factory.ChatDictationProvider.IsAvailable.Returns(available);
        Factory.UserSettingsService.IsChatDictationAutoSendEnabledAsync(Arg.Any<CancellationToken>()).Returns(saved);
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/settings/ai/dictation");
        using var response = await Client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var data = (await ReadAsync<ChatDictationSettings>(response)).Data!;
        Assert.That(data, Is.EqualTo(new ChatDictationSettings(available, mode)));
    }

    [TestCase(true, "send", true)]
    [TestCase(true, "review", false)]
    [TestCase(true, "unknown", null)]
    [TestCase(false, "send", null)]
    public async Task DictationPreference_Update_ValidatesAvailabilityAndMode(bool available, string mode, bool? selected)
    {
        Factory.ChatDictationProvider.IsAvailable.Returns(available);
        using var request = AuthorizedRequest(HttpMethod.Put, "/api/settings/ai/dictation",
            new UpdateChatDictationSettingsRequest { Mode = mode });
        using var response = await Client.SendAsync(request);
        if (selected is { } expected)
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await ReadAsync<ChatDictationSettings>(response)).Data,
                Is.EqualTo(new ChatDictationSettings(true, mode)));
            await Factory.UserSettingsService.Received(1).UpdateChatDictationAutoSendAsync(expected, Arg.Any<CancellationToken>());
        }
        else
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            await Factory.UserSettingsService.DidNotReceive()
                .UpdateChatDictationAutoSendAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>());
        }
    }

    [Test]
    public async Task ContextPreference_Get_ReportsOffUnderDefaultPolicy()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/settings/ai/context");
        using var response = await Client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var data = (await ReadAsync<ChatContextSettings>(response)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(data.AvailableStrategies.Select(option => option.Key), Is.EqualTo(new[] { "off" }));
            Assert.That(data.EffectiveStrategyKey, Is.EqualTo("off"));
        });
    }

    [TestCase("off", true)]
    [TestCase("unknown", false)]
    public async Task ContextPreference_Update_OnlyPersistsAllowedChoices(string key, bool allowed)
    {
        using var request = AuthorizedRequest(HttpMethod.Put, "/api/settings/ai/context",
            new UpdateChatContextSettingsRequest { StrategyKey = key });
        using var response = await Client.SendAsync(request);
        if (allowed)
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await ReadAsync<ChatContextSettings>(response)).Data?.EffectiveStrategyKey, Is.EqualTo(key));
            await Factory.UserSettingsService.Received(1).UpdateChatContextStrategyKeyAsync(key, Arg.Any<CancellationToken>());
        }
        else
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            await Factory.UserSettingsService.DidNotReceive().UpdateChatContextStrategyKeyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        }
    }

    [Test]
    public async Task AgentPermissions_Get_ListsOnlySupportedCapabilitiesAndDefaultsToReadOnly()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/settings/ai/permissions");
        using var response = await Client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var capability = (await ReadAsync<AgentPermissionSettings>(response)).Data!.Capabilities.Single(area => area.Key == "transactions");
        var activity = capability.SubAreas.Single(area => area.Key == "activity");
        Assert.Multiple(() =>
        {
            Assert.That(activity.CanRead, Is.True);
            Assert.That(activity.CanWrite, Is.False);
            Assert.That(activity.Operations.Where(operation => operation.Kind == "read").Select(operation => operation.Key),
                Is.EquivalentTo(new[] { "list", "summaries" }));
            Assert.That(activity.Operations.Where(operation => operation.Kind == "write").Select(operation => operation.Key),
                Is.EquivalentTo(new[] { "renameTransaction", "setDescription", "clearDescription", "setCategory", "clearCategory" }));
            Assert.That(activity.Operations.Where(operation => operation.Kind == "read").All(operation => operation.IsEffective), Is.True);
            Assert.That(activity.Operations.Where(operation => operation.Kind == "write").All(operation => !operation.IsAllowed && !operation.IsEffective), Is.True);
        });
    }

    [Test]
    public async Task AgentPermissions_Update_PersistsAChildDenialWithoutTurningOffItsParent()
    {
        using var request = AuthorizedRequest(HttpMethod.Put, "/api/settings/ai/permissions",
            new SaveAgentPermissionsRequest
            {
                Capabilities = [new() { Key = "transactions", SubAreas = [new() { Key = "activity", CanRead = true,
                    Operations = [new() { Key = "list", IsAllowed = false }] }] }]
            });
        using var response = await Client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var activity = (await ReadAsync<AgentPermissionSettings>(response)).Data!.Capabilities
            .Single(area => area.Key == "transactions").SubAreas.Single(area => area.Key == "activity");
        Assert.Multiple(() =>
        {
            Assert.That(activity.CanRead, Is.True);
            Assert.That(activity.Operations.Single(operation => operation.Key == "list").IsEffective, Is.False);
            Assert.That(activity.Operations.Single(operation => operation.Key == "summaries").IsEffective, Is.True);
        });
    }
}
