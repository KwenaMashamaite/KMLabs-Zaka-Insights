using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;

/// <summary>
/// Represents a transaction row extracted from a Standard Bank petrol-card statement.
/// </summary>
public sealed class StandardBankPetrolCardTransaction
{
    /// <summary>
    /// Gets or sets the transaction identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the associated statement identifier.
    /// </summary>
    public int StatementId { get; set; }

    /// <summary>
    /// Gets or sets the associated statement.
    /// </summary>
    public StandardBankPetrolCardStatement Statement { get; set; } = null!;

    /// <summary>
    /// Gets or sets the transaction date.
    /// </summary>
    public DateTime TransactionDate { get; set; }

    /// <summary>
    /// Gets or sets the transaction time when the provider reports a clock time.
    /// </summary>
    public TimeSpan? TransactionTime { get; set; }

    /// <summary>
    /// Gets or sets the transaction description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the merchant name when supplied.
    /// </summary>
    public string? Merchant { get; set; }

    /// <summary>
    /// Gets or sets the merchant town when supplied.
    /// </summary>
    public string? Town { get; set; }

    /// <summary>
    /// Gets or sets the oil-company name when supplied.
    /// </summary>
    public string? OilCompany { get; set; }

    /// <summary>
    /// Gets or sets the odometer reading when supplied.
    /// </summary>
    public int? Odometer { get; set; }

    /// <summary>
    /// Gets or sets the provider-reported distance since the preceding fuel transaction.
    /// </summary>
    public int? DistanceKilometres { get; set; }

    /// <summary>
    /// Gets or sets the litres purchased when supplied.
    /// </summary>
    public decimal? Litres { get; set; }

    /// <summary>
    /// Gets or sets the transaction total printed on the statement.
    /// </summary>
    [Encrypted]
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Gets or sets the VAT-inclusive amount when supplied.
    /// </summary>
    [Encrypted]
    public decimal? VatInclusiveAmount { get; set; }

    /// <summary>
    /// Gets or sets the interest amount when supplied.
    /// </summary>
    [Encrypted]
    public decimal? InterestAmount { get; set; }

    /// <summary>
    /// Gets or sets the cost per litre when supplied.
    /// </summary>
    [Encrypted]
    public decimal? CostPerLitre { get; set; }

    /// <summary>
    /// Gets or sets the litres per 100 kilometres reported for the transaction.
    /// </summary>
    public decimal? LitresPer100Kilometres { get; set; }

    /// <summary>
    /// Gets or sets the kilometres per litre reported for the transaction.
    /// </summary>
    public decimal? KilometresPerLitre { get; set; }

}
