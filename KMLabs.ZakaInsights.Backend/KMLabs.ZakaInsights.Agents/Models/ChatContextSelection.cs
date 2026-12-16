using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Contains request-scoped input for selecting a model-facing history view.</summary>
/// <param name="OwnerUserId">The authenticated conversation owner.</param>
/// <param name="SessionId">The owned session's identifier.</param>
/// <param name="History">Canonical messages, which the strategy must not mutate.</param>
/// <param name="HistoryTokenBudget">Estimated token budget remaining after request overhead.</param>
/// <param name="MediaTokenEstimate">Conservative estimate per media item.</param>
public sealed record ChatContextSelection(
    string OwnerUserId,
    string SessionId,
    IReadOnlyList<ChatMessage> History,
    long HistoryTokenBudget,
    int MediaTokenEstimate);
