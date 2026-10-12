namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Models;

/// <summary>
/// Contains the raw cells from one Standard Bank petrol-card transaction-table row.
/// </summary>
internal sealed class StandardBankPetrolCardPdfTransactionRow
{
    /// <summary>
    /// Gets or initializes the transaction date cell.
    /// </summary>
    public string Date { get; init; } = string.Empty;

    /// <summary>
    /// Gets or initializes the transaction time cell.
    /// </summary>
    public string? Time { get; init; }

    /// <summary>
    /// Gets or initializes the description cell.
    /// </summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Gets or initializes the merchant cell.
    /// </summary>
    public string? Merchant { get; init; }

    /// <summary>
    /// Gets or initializes the merchant town cell.
    /// </summary>
    public string? Town { get; init; }

    /// <summary>
    /// Gets or initializes the oil-company cell.
    /// </summary>
    public string? OilCompany { get; init; }

    /// <summary>
    /// Gets or initializes the odometer cell.
    /// </summary>
    public string? Odometer { get; init; }

    /// <summary>
    /// Gets or initializes the distance cell.
    /// </summary>
    public string? DistanceKilometres { get; init; }

    /// <summary>
    /// Gets or initializes the litres cell.
    /// </summary>
    public string? Litres { get; init; }

    /// <summary>
    /// Gets or initializes the transaction total cell.
    /// </summary>
    public string TotalAmount { get; init; } = string.Empty;

    /// <summary>
    /// Gets or initializes the VAT-inclusive cell.
    /// </summary>
    public string? VatInclusiveAmount { get; init; }

    /// <summary>
    /// Gets or initializes the interest cell.
    /// </summary>
    public string? InterestAmount { get; init; }

    /// <summary>
    /// Gets or initializes the cost-per-litre cell.
    /// </summary>
    public string? CostPerLitre { get; init; }

    /// <summary>
    /// Gets or initializes the litres-per-100-kilometres cell.
    /// </summary>
    public string? LitresPer100Kilometres { get; init; }

    /// <summary>
    /// Gets or initializes the kilometres-per-litre cell.
    /// </summary>
    public string? KilometresPerLitre { get; init; }
}
