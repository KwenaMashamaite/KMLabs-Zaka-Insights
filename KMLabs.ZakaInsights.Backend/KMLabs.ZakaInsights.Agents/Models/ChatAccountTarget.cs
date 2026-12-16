namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Identifies one imported account without revealing its account number.</summary>
/// <param name="Provider">The financial provider key.</param>
/// <param name="AccountSuffix">The last four characters of the account number shown in the portfolio.</param>
public sealed record ChatAccountTarget(string Provider, string AccountSuffix);
