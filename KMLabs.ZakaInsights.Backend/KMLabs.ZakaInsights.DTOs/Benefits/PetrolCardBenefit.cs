namespace KMLabs.ZakaInsights.DTOs.Benefits;

/// <summary>
/// Represents an employer-provided petrol card and its imported statements.
/// </summary>
/// <param name="Id">The petrol-card identifier.</param>
/// <param name="Provider">The provider that issued the petrol card.</param>
/// <param name="CompanyLimit">The recurring monthly amount funded by the employer.</param>
/// <param name="Statements">The statements imported for the petrol card.</param>
public sealed record PetrolCardBenefit(
    int Id,
    string Provider,
    decimal CompanyLimit,
    IReadOnlyList<PetrolCardStatement> Statements);
