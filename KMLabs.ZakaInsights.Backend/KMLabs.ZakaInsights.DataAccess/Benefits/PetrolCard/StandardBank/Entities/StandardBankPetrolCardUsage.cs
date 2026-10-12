namespace KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;

/// <summary>
/// Represents the provider-reported fuel-consumption information printed on a Standard Bank petrol-card statement.
/// </summary>
public sealed class StandardBankPetrolCardUsage
{
    /// <summary>
    /// Gets or sets the usage identifier.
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
    /// Gets or sets the total kilometres reported by the provider for fuel usage.
    /// </summary>
    public int KilometresCovered { get; set; }

    /// <summary>
    /// Gets or sets the total litres reported by the provider for fuel usage.
    /// </summary>
    public decimal LitresFuelled { get; set; }

    /// <summary>
    /// Gets or sets the average litres per 100 kilometres reported by the provider.
    /// </summary>
    public decimal AverageLitresPer100Kilometres { get; set; }

    /// <summary>
    /// Gets or sets the average kilometres per litre reported by the provider.
    /// </summary>
    public decimal AverageKilometresPerLitre { get; set; }
}
