using KMLabs.ZakaInsights.Agents.Context;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

/// <summary>Checks that model-facing context can change without truncating saved conversations.</summary>
public sealed class ChatContextStrategyTests
{
    [Test]
    public async Task SelectAsync_LimitedBudget_ReturnsOnlyRecentCompleteExchangeInOrder()
    {
        ChatMessage[] history =
        [
            new(ChatRole.User, "An earlier question with enough text to exceed the remaining budget."),
            new(ChatRole.Assistant, "Earlier answer."),
            new(ChatRole.User, "Recent question"),
            new(ChatRole.Assistant, "Recent answer")
        ];
        var strategy = new SlidingWindowChatContextStrategy();

        var selected = await strategy.SelectAsync(new ChatContextSelection("owner", "session", history, 80, 1024), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(selected, Is.EqualTo(history.Skip(2).ToArray()));
            Assert.That(history, Has.Length.EqualTo(4));
            Assert.That(history[0].Text, Does.StartWith("An earlier question"));
        });
    }

    [Test]
    public async Task SelectAsync_PairedToolMessagesRemainTogether_AndUnfinishedExchangeIsNotReplayed()
    {
        ChatMessage[] complete =
        [
            new(ChatRole.User, "Which transactions?"),
            new(ChatRole.Assistant, [new FunctionCallContent("call-1", "FindTransactions", null)]),
            new(ChatRole.Tool, [new FunctionResultContent("call-1", "[]")]),
            new(ChatRole.Assistant, "No matches.")
        ];
        var strategy = new SlidingWindowChatContextStrategy();

        var selected = await strategy.SelectAsync(new ChatContextSelection("owner", "session", complete, 10_000, 1024), CancellationToken.None);
        var unfinished = complete.Concat([
            new ChatMessage(ChatRole.User, "Now show savings."),
            new ChatMessage(ChatRole.Assistant, [new FunctionCallContent("call-2", "FindSavings", null)])
        ]).ToArray();
        var rejected = await strategy.SelectAsync(new ChatContextSelection("owner", "session", unfinished, 10_000, 1024), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(selected, Is.EqualTo(complete));
            Assert.That(rejected, Is.Empty);
            Assert.That(unfinished, Has.Length.EqualTo(6));
        });
    }

    [Test]
    public async Task SelectAsync_TooLittleSpaceForOlderMedia_DropsWholeTurnWithoutMutatingImage()
    {
        var image = new DataContent(new byte[] { 1 }, "image/png");
        ChatMessage[] history =
        [
            new(ChatRole.User, [image]),
            new(ChatRole.Assistant, "Previous attachment."),
            new(ChatRole.User, "New question."),
            new(ChatRole.Assistant, "New answer.")
        ];
        var strategy = new SlidingWindowChatContextStrategy();
        var selected = await strategy.SelectAsync(new ChatContextSelection("owner", "session", history, 100, 2048), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(selected, Is.EqualTo(history.Skip(2).ToArray()));
            Assert.That(history[0].Contents.Single(), Is.SameAs(image));
        });
    }

    [Test]
    public async Task GetAsync_HostDisablesPreviouslySavedStrategy_FallsBackWithoutRewritingIt()
    {
        var userSettings = Substitute.For<IUserSettingsService>();
        userSettings.GetChatContextStrategyKeyAsync().Returns("sliding-window");
        var manager = CreateManager(userSettings, new ChatContextOptions { Enabled = false });

        var state = await manager.GetAsync(CancellationToken.None);
        var rejected = await manager.TrySaveAsync("sliding-window", CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(state.Enabled, Is.False);
            Assert.That(state.SelectedStrategyKey, Is.EqualTo("sliding-window"));
            Assert.That(state.EffectiveStrategyKey, Is.EqualTo("off"));
            Assert.That(state.AvailableStrategies.Select(option => option.Key), Is.EqualTo(new[] { "off" }));
            Assert.That(rejected, Is.Null);
        });
        await userSettings.DidNotReceive().UpdateChatContextStrategyKeyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task SelectAsync_ReservesCurrentInputSystemToolsAndOutput_AndAppliesPreferenceNextTurn()
    {
        var userSettings = Substitute.For<IUserSettingsService>();
        userSettings.GetChatContextStrategyKeyAsync().Returns("unavailable-old-strategy", "sliding-window");
        var manager = CreateManager(userSettings, new ChatContextOptions
        {
            Enabled = true,
            TokenLimit = 300,
            SystemAndToolReserve = 100,
            ResponseReserve = 100,
            MediaTokenEstimate = 100
        });
        ChatMessage[] history =
        [
            new(ChatRole.User, "Old question"),
            new(ChatRole.Assistant, "Old answer")
        ];
        var active = new ChatMessage(ChatRole.User, new string('x', 110));

        var full = await manager.SelectAsync("owner", "session", history, [active], CancellationToken.None);
        var bounded = await manager.SelectAsync("owner", "session", history, [active], CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(full, Is.SameAs(history));
            Assert.That(bounded, Is.Empty);
            Assert.That(active.Text, Has.Length.EqualTo(110));
        });
    }

    [Test]
    public void SettingsSnapshot_ChatContextMigration_MatchesCurrentModelWithoutOpeningDatabase()
    {
        var options = new DbContextOptionsBuilder<SettingsDbContext>()
            .UseNpgsql("Host=127.0.0.1;Database=unused;Username=unused")
            .Options;
        using var db = new SettingsDbContext(options, Substitute.For<IDataEncryptor>());

        Assert.That(db.Database.HasPendingModelChanges(), Is.False);
    }

    private static ChatContextManager CreateManager(IUserSettingsService settings, ChatContextOptions policy)
    {
        var options = Substitute.For<IOptionsMonitor<ChatContextOptions>>();
        options.CurrentValue.Returns(policy);
        return new ChatContextManager(settings, options, [new SlidingWindowChatContextStrategy()]);
    }
}
