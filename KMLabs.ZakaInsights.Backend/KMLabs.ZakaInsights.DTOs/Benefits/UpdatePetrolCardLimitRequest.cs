namespace KMLabs.ZakaInsights.DTOs.Benefits;

/// <summary>
/// Defines the recurring monthly amount funded by the employer for a petrol card.
/// </summary>
/// <param name="CompanyLimit">The non-negative monthly company contribution.</param>
public sealed record UpdatePetrolCardLimitRequest(decimal CompanyLimit);
