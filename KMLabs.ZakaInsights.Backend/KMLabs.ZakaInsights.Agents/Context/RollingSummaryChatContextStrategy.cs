using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Agents.Context;

/// <summary>Keeps a bounded older recap and recent complete exchanges without changing retained chat.</summary>
public sealed class RollingSummaryChatContextStrategy : IChatContextStrategy
{
    /// <summary>Gets the stable key for the rolling-summary strategy.</summary>
    public const string StrategyKey = "rolling-summary";
    private const long MaximumSummaryBudget = 1152;
    private readonly SlidingWindowChatContextStrategy _window;
    private readonly IChatContextCheckpointStore _checkpoints;
    private readonly ILogger<RollingSummaryChatContextStrategy> _logger;

    /// <summary>Constructs the strategy from the bounded window and owned checkpoint store.</summary>
    /// <param name="window">The recent-exchange fallback strategy.</param>
    /// <param name="checkpoints">Persists encrypted recap state when history is retained.</param>
    /// <param name="logger">Records safe fallback diagnostics without conversation content.</param>
    public RollingSummaryChatContextStrategy(
        SlidingWindowChatContextStrategy window,
        IChatContextCheckpointStore checkpoints,
        ILogger<RollingSummaryChatContextStrategy> logger)
    {
        _window = window;
        _checkpoints = checkpoints;
        _logger = logger;
    }

    /// <inheritdoc />
    public ChatContextStrategyOption Option { get; } = new(
        StrategyKey, "Rolling summary and recent messages", "Use a short recap of older turns and keep recent exchanges. Saved conversations stay intact.");

    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<ChatMessage>> SelectAsync(ChatContextSelection selection, CancellationToken ct)
    {
        var fallback = await _window.SelectAsync(selection, ct);
        var budget = Math.Min(MaximumSummaryBudget, selection.HistoryTokenBudget / 3);
        if (fallback.Count == selection.History.Count || budget < 200)
        {
            return fallback;
        }

        try
        {
            var recent = await _window.SelectAsync(
                selection with { HistoryTokenBudget = selection.HistoryTokenBudget - budget }, ct);
            var older = selection.History.Take(selection.History.Count - recent.Count).ToArray();
            var excerpts = RollingChatRecapBuilder.Extract(older, ct);
            if (excerpts.Count == 0)
            {
                return fallback;
            }

            var digest = RollingChatRecapBuilder.Fingerprint(excerpts);
            ChatContextCheckpointState? state = null;
            if (_checkpoints.IsPersistent)
            {
                state = await _checkpoints.ReadAsync(selection.OwnerUserId, selection.SessionId, ct);
                if (state is null)
                {
                    return [];
                }
            }

            var cached = state?.Checkpoint;
            var summary = cached is not null && cached.SourceDigest == digest && cached.TokenBudget == budget
                ? cached.Summary
                : null;
            if (string.IsNullOrWhiteSpace(summary))
            {
                summary = RollingChatRecapBuilder.Fit(excerpts, budget, selection.MediaTokenEstimate);
                if (summary is null)
                {
                    return fallback;
                }

                if (state is not null && !await _checkpoints.TrySaveAsync(
                        selection.OwnerUserId, selection.SessionId, state.Revision, new ChatContextCheckpoint(digest, budget, summary), ct))
                {
                    var current = await _checkpoints.ReadAsync(selection.OwnerUserId, selection.SessionId, ct);
                    return current is null ? [] : fallback;
                }
            }

            var recap = new ChatMessage(ChatRole.Assistant, summary);
            if (ChatContextTokenEstimate.ForMessages([recap], selection.MediaTokenEstimate) > budget)
            {
                return fallback;
            }

            return recent.Prepend(recap).ToArray();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception failure)
        {
            _logger.LogWarning("Financial Chat used the recent-window fallback. FailureType={FailureType}", failure.GetType().Name);
            return fallback;
        }
    }
}
