using KMLabs.ZakaInsights.DTOs.Agent;

namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>Coordinates interactive requests and their terminal outcomes within the current host process.</summary>
public sealed class FinancialChatTurnCoordinator(TimeProvider timeProvider)
{
    private const int MaximumRetained = 256;
    private readonly object _sync = new();
    private readonly Dictionary<(string Owner, Guid Turn), Turn> _turns = new();

    /// <summary>Runs one turn and prevents duplicate execution or overlapping work in the owned session.</summary>
    public async Task<AgentChatResponse> RunAsync(string owner, AgentChatRequest request, FinancialChatActivity activity,
        Func<CancellationToken, Task<AgentChatResponse>> execute, CancellationToken ct)
    {
        var key = (owner, request.TurnId ?? Guid.NewGuid());
        Turn turn;
        lock (_sync)
        {
            RemoveExpired();
            if (_turns.TryGetValue(key, out var duplicate))
            {
                // A replay never invokes inference or repeats a write.
                if (duplicate.Completion.Task.IsCompletedSuccessfully && duplicate.Completion.Task.Result.Reply is { } reply)
                {
                    return reply;
                }

                throw new FinancialChatTurnConflictException();
            }

            if (_turns.Count >= MaximumRetained)
            {
                // Completed results live briefly; favor capacity for new turns while failing closed on unknown IDs.
                var oldest = _turns.Where(pair => pair.Value.Completion.Task.IsCompleted)
                    .OrderBy(pair => pair.Value.ExpiresAt).FirstOrDefault();
                if (oldest.Value is not null) _turns.Remove(oldest.Key);
            }

            if (_turns.Count >= MaximumRetained ||
                (!string.IsNullOrWhiteSpace(request.SessionId) && _turns.Any(pair =>
                    pair.Key.Owner == owner && !pair.Value.Completion.Task.IsCompleted &&
                    (pair.Value.SessionId == request.SessionId || pair.Value.RequestedSessionId == request.SessionId))))
            {
                throw new FinancialChatTurnConflictException();
            }

            turn = new Turn(request.SessionId);
            _turns.Add(key, turn);
        }

        activity.TrackTurn(sessionId =>
        {
            lock (_sync) turn.SessionId = sessionId;
        });
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, turn.Stop.Token);
        try
        {
            var reply = await execute(linked.Token);
            Finish(turn, new("completed", reply.SessionId, reply));
            return reply;
        }
        catch (OperationCanceledException) when (linked.IsCancellationRequested)
        {
            Finish(turn, new("interrupted", turn.SessionId, ConfirmedWrites: activity.ConfirmedWrites,
                WriteOutcomeUnknown: activity.WriteOutcomeUnknown));
            throw;
        }
        catch
        {
            Finish(turn, new("failed", turn.SessionId, ConfirmedWrites: activity.ConfirmedWrites,
                WriteOutcomeUnknown: activity.WriteOutcomeUnknown));
            throw;
        }
    }

    /// <summary>Cancels the matching owned turn and waits until the prior run has settled.</summary>
    public async Task<FinancialChatTurnStatus> InterruptAsync(string owner, Guid turnId, CancellationToken ct)
    {
        Turn? turn;
        lock (_sync)
        {
            RemoveExpired();
            _turns.TryGetValue((owner, turnId), out turn);
        }

        if (turn is null) return new("unknown");

        if (!turn.Completion.Task.IsCompleted)
        {
            // CancelAsync avoids running cancellation callbacks under the coordinator lock.
            await turn.Stop.CancelAsync();
        }

        try
        {
            return await turn.Completion.Task.WaitAsync(TimeSpan.FromSeconds(8), ct);
        }
        catch (TimeoutException)
        {
            return new("running");
        }
    }

    private void Finish(Turn turn, FinancialChatTurnStatus status)
    {
        lock (_sync)
        {
            turn.ExpiresAt = timeProvider.GetUtcNow().AddMinutes(2);
            turn.Completion.TrySetResult(status);
        }
    }

    private void RemoveExpired()
    {
        foreach (var pair in _turns.Where(pair => pair.Value.ExpiresAt <= timeProvider.GetUtcNow()).ToArray())
        {
            _turns.Remove(pair.Key);
        }
    }

    private sealed class Turn(string? requestedSessionId)
    {
        public string? RequestedSessionId { get; } = requestedSessionId;
        public string? SessionId { get; set; }
        public DateTimeOffset ExpiresAt { get; set; } = DateTimeOffset.MaxValue;
        public CancellationTokenSource Stop { get; } = new();
        public TaskCompletionSource<FinancialChatTurnStatus> Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
