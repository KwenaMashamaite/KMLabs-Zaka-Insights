namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Identifies the already-resolved exact imported transaction by its provider, ID and date.</summary>
/// <param name="Provider">The registered provider returned by a Financial Chat read tool.</param>
/// <param name="Id">The exact owned record ID.</param>
/// <param name="Date">The transaction day from the verified read result.</param>
public sealed record TransactionChatTarget(string Provider, int Id, DateTime Date);
