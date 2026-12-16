namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Edits one existing transaction-specific name rule without affecting previously matching records.</summary>
/// <param name="Target">The resolved rule.</param>
/// <param name="Name">The requested replacement name.</param>
/// <param name="ApplyToFutureTransactions">Whether future matching transactions should use the name.</param>
public sealed record ChatNameRuleEditRequest(ChatProviderRuleTarget Target, string Name, bool ApplyToFutureTransactions);
