namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Identifies one account-owned custom transfer rule.</summary>
/// <param name="RuleId">The exact custom rule identifier returned by the read tool.</param>
public sealed record ChatTransferRuleTarget(int RuleId);
