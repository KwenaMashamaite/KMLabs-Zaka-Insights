using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Updates one split part without changing the imported parent transaction.</summary>
/// <param name="Target">The exact split child transaction.</param>
/// <param name="Changes">The approved replacement description, amount and category.</param>
public sealed record TransactionChatSplitEdit(TransactionChatTarget Target, UpdateZInSplitTransactionRequest Changes);
