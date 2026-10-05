namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Models;

/// <summary>
/// Contains provider-reported fuel-usage values parsed from a Standard Bank petrol-card statement.
/// </summary>
internal sealed class StandardBankPetrolCardUsageImport
{
    /// <summary>Gets or initializes the kilometres covered.</summary>
    public int KilometresCovered { get; init; }

    /// <summary>Gets or initializes the litres fuelled.</summary>
    public decimal LitresFuelled { get; init; }

    /// <summary>Gets or initializes the average litres per 100 kilometres.</summary>
    public decimal AverageLitresPer100Kilometres { get; init; }

    /// <summary>Gets or initializes the average kilometres per litre.</summary>
    public decimal AverageKilometresPerLitre { get; init; }
}
