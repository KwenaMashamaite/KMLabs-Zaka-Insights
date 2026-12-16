using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.DTOs.Agent;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

public sealed class FinancialChatTurnCoordinatorTests
{
    [Test]
    public async Task InterruptAsync_OtherOwnerCannotInterrupt_AndOwnerWaitsForSettlement()
    {
        var coordinator = new FinancialChatTurnCoordinator(TimeProvider.System);
        using var activity = new FinancialChatActivity();
        var requested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var settle = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var key = Guid.NewGuid();
        var first = coordinator.RunAsync("owner", new AgentChatRequest { TurnId = key, SessionId = "owned" }, activity,
            async token =>
            {
                using var registration = token.Register(() => requested.TrySetResult());
                await settle.Task;
                token.ThrowIfCancellationRequested();
                return Reply("owned");
            }, CancellationToken.None);

        Assert.That((await coordinator.InterruptAsync("different-owner", key, CancellationToken.None)).State, Is.EqualTo("unknown"));
        Assert.That(requested.Task.IsCompleted, Is.False);

        var stop = coordinator.InterruptAsync("owner", key, CancellationToken.None);
        await requested.Task.WaitAsync(TimeSpan.FromSeconds(1));
        Assert.That(stop.IsCompleted, Is.False);

        settle.TrySetResult();
        await AssertCancelAsync(first);
        Assert.That((await stop).State, Is.EqualTo("interrupted"));
    }

    [Test]
    public async Task RunAsync_DuplicateCompletedTurn_ReturnsReplyWithoutReplayingWrites()
    {
        var coordinator = new FinancialChatTurnCoordinator(TimeProvider.System);
        var calls = 0;
        var request = new AgentChatRequest { TurnId = Guid.NewGuid(), SessionId = "owned" };
        using var activity = new FinancialChatActivity();
        Task<AgentChatResponse> Execute(CancellationToken token)
        {
            calls++;
            return Task.FromResult(Reply("owned"));
        }

        var first = await coordinator.RunAsync("owner", request, activity, Execute, CancellationToken.None);
        var replay = await coordinator.RunAsync("owner", request, activity, Execute, CancellationToken.None);

        Assert.That(replay, Is.SameAs(first));
        Assert.That(calls, Is.EqualTo(1));
        var outcome = await coordinator.InterruptAsync("owner", request.TurnId!.Value, CancellationToken.None);
        Assert.That(outcome.Reply, Is.SameAs(first));
    }

    [Test]
    public async Task RunAsync_SameOwnedSessionInFlight_RejectsAnotherTurn()
    {
        var coordinator = new FinancialChatTurnCoordinator(TimeProvider.System);
        using var activity = new FinancialChatActivity();
        var firstCompletion = new TaskCompletionSource<AgentChatResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = coordinator.RunAsync("owner", new AgentChatRequest { TurnId = Guid.NewGuid(), SessionId = "owned" },
            activity, _ => firstCompletion.Task, CancellationToken.None);
        var overlapped = false;
        Assert.ThrowsAsync<FinancialChatTurnConflictException>(() => coordinator.RunAsync("owner",
            new AgentChatRequest { TurnId = Guid.NewGuid(), SessionId = "owned" }, activity,
            _ => { overlapped = true; return Task.FromResult(Reply("owned")); }, CancellationToken.None));
        firstCompletion.TrySetResult(Reply("owned"));
        await first;
        Assert.That(overlapped, Is.False);
    }

    [Test]
    public async Task InterruptAsync_ResponseCompletesDuringCancellation_ReturnsTheOriginalReply()
    {
        var coordinator = new FinancialChatTurnCoordinator(TimeProvider.System);
        using var activity = new FinancialChatActivity();
        var key = Guid.NewGuid();
        var provider = new TaskCompletionSource<AgentChatResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = coordinator.RunAsync("owner", new AgentChatRequest { TurnId = key }, activity,
            _ => provider.Task, CancellationToken.None);
        var interrupt = coordinator.InterruptAsync("owner", key, CancellationToken.None);
        var original = Reply("owned");
        provider.TrySetResult(original);

        Assert.That(await first, Is.SameAs(original));
        var outcome = await interrupt;
        Assert.That(outcome.State, Is.EqualTo("completed"));
        Assert.That(outcome.Reply, Is.SameAs(original));
    }

    private static async Task AssertCancelAsync(Task<AgentChatResponse> run)
    {
        try
        {
            await run;
            Assert.Fail("Expected the interrupted operation to observe cancellation.");
        }
        catch (OperationCanceledException)
        {
            // Expected: the server cannot release another turn until this one settles.
        }
    }

    private static AgentChatResponse Reply(string session) =>
        new(session, new FinancialChatResponse { Summary = "Known result" }, null, null);
}
