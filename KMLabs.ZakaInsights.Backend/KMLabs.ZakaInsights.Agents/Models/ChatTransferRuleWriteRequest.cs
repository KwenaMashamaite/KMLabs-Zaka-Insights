namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Proposes a future-only transfer matching rule from two verified account-owned examples.</summary>
/// <param name="Name">The explicitly requested name.</param>
/// <param name="Source">The exact outgoing transaction.</param>
/// <param name="Destination">The exact incoming transaction.</param>
/// <param name="RuleId">The existing rule ID for edits, otherwise null.</param>
public sealed record ChatTransferRuleWriteRequest(string Name, TransactionChatTarget Source,
    TransactionChatTarget Destination, int? RuleId = null);
