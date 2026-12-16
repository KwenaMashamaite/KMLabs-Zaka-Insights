using KMLabs.ZakaInsights.Agents.Context;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

/// <summary>Verifies Financial Chat recap behavior using synthetic, attributed conversation messages.</summary>
public sealed class RollingSummaryChatContextTests
{
    [Test]
    public async Task SelectAsync_LongChat_UsesAttributedExactExcerptsAndLatestCompleteExchanges()
    {
        var store = Substitute.For<IChatContextCheckpointStore>();
        var strategy = CreateStrategy(store);
        var history = MakeHistory();

        var messages = await strategy.SelectAsync(Selection(history), CancellationToken.None);
        var recap = messages[0].Text;
        Assert.Multiple(() =>
        {
            Assert.That(recap, Does.StartWith("Earlier conversation excerpts"));
            Assert.That(recap, Does.Contain("R1,234.56").And.Contain("September 2026").And.Contain("Earlier assistant, unverified now"));
            Assert.That(messages[^1], Is.SameAs(history[^1]));
            Assert.That(history, Has.Length.EqualTo(12));
            Assert.That(history[0].Text, Does.StartWith("Budget turn 0."));
        });
        await store.DidNotReceive().TrySaveAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<long>(), Arg.Any<ChatContextCheckpoint>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task SelectAsync_ChangedHistoricalSource_ReplacesCheckpointAndDoesNotRepeatRemovedExcerpt()
    {
        var store = Substitute.For<IChatContextCheckpointStore>();
        store.IsPersistent.Returns(true);
        store.ReadAsync("owner", "session", Arg.Any<CancellationToken>())
            .Returns(new ChatContextCheckpointState(9, new ChatContextCheckpoint("digest-of-removed-sources", 300, "Previously removed item R9,999")));
        store.TrySaveAsync("owner", "session", 9, Arg.Any<ChatContextCheckpoint>(), Arg.Any<CancellationToken>())
            .Returns(true);
        var history = MakeHistory();

        var messages = await CreateStrategy(store).SelectAsync(Selection(history), CancellationToken.None);

        Assert.That(string.Join('\n', messages.Select(item => item.Text)), Does.Not.Contain("R9,999"));
        await store.Received(1).TrySaveAsync("owner", "session", 9,
            Arg.Is<ChatContextCheckpoint>(item => item.SourceDigest != "digest-of-removed-sources" &&
                item.Summary.Contains("R1,234.56", StringComparison.Ordinal)), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task SelectAsync_RetrySamePrefix_ReusesExistingRevisionWithoutOverwritingIt()
    {
        var store = Substitute.For<IChatContextCheckpointStore>();
        store.IsPersistent.Returns(true);
        var state = new ChatContextCheckpointState(0, null);
        store.ReadAsync("owner", "session", Arg.Any<CancellationToken>()).Returns(_ => state);
        store.TrySaveAsync("owner", "session", 0, Arg.Any<ChatContextCheckpoint>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                state = new ChatContextCheckpointState(1, call.ArgAt<ChatContextCheckpoint>(3));
                return true;
            });
        var strategy = CreateStrategy(store);
        var selection = Selection(MakeHistory());

        var first = await strategy.SelectAsync(selection, CancellationToken.None);
        var repeated = await strategy.SelectAsync(selection, CancellationToken.None);

        Assert.That(repeated[0].Text, Is.EqualTo(first[0].Text));
        await store.Received(1).TrySaveAsync("owner", "session", Arg.Any<long>(), Arg.Any<ChatContextCheckpoint>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task SelectAsync_StorageFailureOrDeletion_KeepsOnlySafeContext()
    {
        var store = Substitute.For<IChatContextCheckpointStore>();
        store.IsPersistent.Returns(true);
        var selection = Selection(MakeHistory());
        var strategy = CreateStrategy(store);
        store.ReadAsync("owner", "session", Arg.Any<CancellationToken>())
            .Returns(Task.FromException<ChatContextCheckpointState?>(new InvalidOperationException("unavailable")));
        var failed = await strategy.SelectAsync(selection, CancellationToken.None);
        store.ReadAsync("owner", "session", Arg.Any<CancellationToken>()).Returns((ChatContextCheckpointState?)null);
        var removed = await strategy.SelectAsync(selection, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(failed, Is.Not.Empty);
            Assert.That(failed[0].Text, Does.Not.StartWith("Earlier conversation excerpts"));
            Assert.That(failed[^1], Is.SameAs(selection.History[^1]));
            Assert.That(removed, Is.Empty);
        });
    }

    [Test]
    public async Task GetAsync_ExplicitHostAllowListExcludesRollingStrategy_EffectiveSelectionRemainsOff()
    {
        var user = Substitute.For<IUserSettingsService>();
        user.GetChatContextStrategyKeyAsync().Returns("rolling-summary");
        var options = Substitute.For<IOptionsMonitor<ChatContextOptions>>();
        options.CurrentValue.Returns(new ChatContextOptions { Enabled = true, AllowedStrategyKeys = ["sliding-window"] });
        var checkpoints = Substitute.For<IChatContextCheckpointStore>();
        var manager = new ChatContextManager(user, options, [new SlidingWindowChatContextStrategy(), CreateStrategy(checkpoints)]);

        var settings = await manager.GetAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(settings.SelectedStrategyKey, Is.EqualTo("rolling-summary"));
            Assert.That(settings.EffectiveStrategyKey, Is.EqualTo("off"));
            Assert.That(settings.AvailableStrategies.Select(item => item.Key), Is.EqualTo(new[] { "off", "sliding-window" }));
        });
    }

    private static ChatContextSelection Selection(IReadOnlyList<ChatMessage> history)
    {
        return new ChatContextSelection("owner", "session", history, 960, 2048);
    }

    private static RollingSummaryChatContextStrategy CreateStrategy(IChatContextCheckpointStore store)
    {
        return new RollingSummaryChatContextStrategy(new SlidingWindowChatContextStrategy(), store,
            NullLogger<RollingSummaryChatContextStrategy>.Instance);
    }

    private static ChatMessage[] MakeHistory()
    {
        return Enumerable.Range(0, 6).SelectMany(index => new ChatMessage[]
        {
            new(ChatRole.User, $"Budget turn {index}. " + new string('x', 245)),
            new(ChatRole.Assistant, """{"summary":"The selected budget was R1,234.56 in September 2026."}""")
        }).ToArray();
    }
}
