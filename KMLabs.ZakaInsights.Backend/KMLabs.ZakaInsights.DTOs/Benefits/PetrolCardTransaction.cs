namespace KMLabs.ZakaInsights.DTOs.Benefits;

/// <summary>
/// Represents a complete transaction-table row from a petrol-card statement.
/// </summary>
public sealed record PetrolCardTransaction(
    int Id,
    DateTime TransactionDate,
    TimeSpan? TransactionTime,
    string Description,
    string? Merchant,
    string? Town,
    string? OilCompany,
    int? Odometer,
    int? DistanceKilometres,
    decimal? Litres,
    decimal TotalAmount,
    decimal? VatInclusiveAmount,
    decimal? InterestAmount,
    decimal? CostPerLitre,
    decimal? LitresPer100Kilometres,
    decimal? KilometresPerLitre);
