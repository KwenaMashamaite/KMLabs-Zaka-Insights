namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Updates the monthly company contribution tracked for one imported petrol card.</summary>
/// <param name="Provider">The provider shown for the owned card.</param>
/// <param name="PetrolCardId">The exact internal petrol-card identifier, not the card number.</param>
/// <param name="CompanyLimit">The new monthly tracked amount; zero is allowed.</param>
public sealed record ChatTrackedPetrolCardLimitRequest(string Provider, int PetrolCardId, decimal CompanyLimit);
