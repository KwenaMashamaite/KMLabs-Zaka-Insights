using KMLabs.ZakaInsights.DTOs.Agent;

namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>
/// Delivers model-free progress stages to the observer for an interactive request.
/// </summary>
public sealed class FinancialChatActivity : IDisposable
{
    private readonly SemaphoreSlim _serial = new(1);
    private FinancialChatActivityStage? _lastStage;
    private Action<string>? _onSession;

    internal IReadOnlyList<FinancialChatRecordDestination> ConfirmedWrites { get; private set; } = [];
    internal bool WriteOutcomeUnknown { get; private set; }

    internal void TrackTurn(Action<string> onSession) => _onSession = onSession;

    internal void RecordSession(string sessionId) => _onSession?.Invoke(sessionId);

    internal void RecordInterruptedWrites(IReadOnlyList<FinancialChatRecordDestination> confirmed, bool unknown)
    {
        ConfirmedWrites = confirmed;
        WriteOutcomeUnknown = unknown;
    }
    private Func<FinancialChatActivityStage, CancellationToken, ValueTask>? _observer;

    /// <summary>
    /// Sets the scoped request observer before the agent runs.
    /// </summary>
    /// <param name="observer">A callback supplied by the streaming transport.</param>
    public void Observe(Func<FinancialChatActivityStage, CancellationToken, ValueTask> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        if (_observer is not null)
        {
            throw new InvalidOperationException("The chat activity observer is already registered.");
        }

        _observer = observer;
    }

    /// <summary>
    /// Publishes a safe stage in order, coalescing consecutive repetitions.
    /// </summary>
    /// <param name="stage">The observed stage of a real operation.</param>
    /// <param name="ct">The cancellation token for the associated request.</param>
    public async ValueTask ReportAsync(FinancialChatActivityStage stage, CancellationToken ct)
    {
        var observer = _observer;
        if (observer is null)
        {
            return;
        }

        await _serial.WaitAsync(ct);
        try
        {
            if (_lastStage != stage)
            {
                await observer(stage, ct);
                _lastStage = stage;
            }
        }
        finally
        {
            _serial.Release();
        }
    }
    /// <inheritdoc />
    public void Dispose()
    {
        _serial.Dispose();
    }
}
