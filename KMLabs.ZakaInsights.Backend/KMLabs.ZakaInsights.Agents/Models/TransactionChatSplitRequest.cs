using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Proposes the exact approved split for a single imported transaction.</summary>
/// <param name="Target">The imported transaction, not a split child.</param>
/// <param name="Children">The complete set of explicitly requested split allocations.</param>
public sealed record TransactionChatSplitRequest(TransactionChatTarget Target, IReadOnlyList<SaveZInTransactionSplitChildRequest> Children);
