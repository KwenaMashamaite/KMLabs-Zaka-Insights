namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Models;

/// <summary>
/// Contains one strongly typed transaction row parsed from a Standard Bank petrol-card statement.
/// </summary>
internal sealed class StandardBankPetrolCardTransactionImport
{
    /// <summary>Gets or initializes the transaction date.</summary>
    public DateTime TransactionDate { get; init; }

    /// <summary>Gets or initializes the transaction time when the statement reports a valid clock time.</summary>
    public TimeSpan? TransactionTime { get; init; }

    /// <summary>Gets or initializes the transaction description.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>Gets or initializes the merchant name.</summary>
    public string? Merchant { get; init; }

    /// <summary>Gets or initializes the merchant town.</summary>
    public string? Town { get; init; }

    /// <summary>Gets or initializes the oil-company name.</summary>
    public string? OilCompany { get; init; }

    /// <summary>Gets or initializes the odometer reading.</summary>
    public int? Odometer { get; init; }

    /// <summary>Gets or initializes the distance in kilometres.</summary>
    public int? DistanceKilometres { get; init; }

    /// <summary>Gets or initializes the litres purchased.</summary>
    public decimal? Litres { get; init; }

    /// <summary>Gets or initializes the provider-reported row total.</summary>
    public decimal TotalAmount { get; init; }

    /// <summary>Gets or initializes the VAT-inclusive amount.</summary>
    public decimal? VatInclusiveAmount { get; init; }

    /// <summary>Gets or initializes the interest amount.</summary>
    public decimal? InterestAmount { get; init; }

    /// <summary>Gets or initializes the cost per litre.</summary>
    public decimal? CostPerLitre { get; init; }

    /// <summary>Gets or initializes the litres per 100 kilometres.</summary>
    public decimal? LitresPer100Kilometres { get; init; }

    /// <summary>Gets or initializes the kilometres per litre.</summary>
    public decimal? KilometresPerLitre { get; init; }
}
