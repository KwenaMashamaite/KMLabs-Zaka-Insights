namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Changes a single account-owned transaction's displayed value.</summary>
/// <param name="Target">The exact record.</param>
/// <param name="Value">The explicitly requested new value.</param>
public sealed record TransactionChatValueEdit(TransactionChatTarget Target, string Value);
