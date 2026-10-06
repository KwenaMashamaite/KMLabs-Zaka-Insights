namespace KMLabs.ZakaInsights.DTOs.Benefits;

/// <summary>
/// Represents the recurring employer-funded limit saved for a petrol card.
/// </summary>
/// <param name="Provider">The provider that owns the petrol-card record.</param>
/// <param name="PetrolCardId">The petrol-card identifier.</param>
/// <param name="CompanyLimit">The recurring monthly amount funded by the employer.</param>
public sealed record PetrolCardLimit(string Provider, int PetrolCardId, decimal CompanyLimit);
