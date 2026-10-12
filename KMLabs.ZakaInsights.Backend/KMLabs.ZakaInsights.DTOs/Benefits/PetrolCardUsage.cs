namespace KMLabs.ZakaInsights.DTOs.Benefits;

/// <summary>
/// Represents provider-reported fuel usage information from a petrol-card statement.
/// </summary>
public sealed record PetrolCardUsage(
    int KilometresCovered,
    decimal LitresFuelled,
    decimal AverageLitresPer100Kilometres,
    decimal AverageKilometresPerLitre);
