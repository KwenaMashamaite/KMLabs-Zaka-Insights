namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Identifies one explicitly resolved rule owned by the current account.</summary>
/// <param name="Provider">The registered financial provider.</param>
/// <param name="RuleId">The exact rule identifier.</param>
public sealed record ChatProviderRuleTarget(string Provider, int RuleId);
