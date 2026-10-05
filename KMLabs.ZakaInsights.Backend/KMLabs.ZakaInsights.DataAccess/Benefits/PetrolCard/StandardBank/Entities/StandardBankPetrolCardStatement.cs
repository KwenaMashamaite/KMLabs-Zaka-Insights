using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;

/// <summary>
/// Represents a retained Standard Bank petrol-card statement and its imported source metadata.
/// </summary>
public sealed class StandardBankPetrolCardStatement
{
    /// <summary>
    /// Gets or sets the statement identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the associated Standard Bank petrol-card identifier.
    /// </summary>
    public int PetrolCardId { get; set; }

    /// <summary>
    /// Gets or sets the associated Standard Bank petrol card.
    /// </summary>
    public StandardBankPetrolCard PetrolCard { get; set; } = null!;

    /// <summary>
    /// Gets or sets the month represented by the statement.
    /// </summary>
    public DateTime StatementMonth { get; set; }

    /// <summary>
    /// Gets or sets the company name printed on the statement.
    /// </summary>
    public string CompanyName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the total fuel spend reported by the provider for the statement.
    /// </summary>
    [Encrypted]
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Gets or sets the stored source document identifier.
    /// </summary>
    public int? DocumentId { get; set; }

    /// <summary>
    /// Gets or sets when the statement was imported.
    /// </summary>
    public DateTime UploadedAtUtc { get; set; }

    /// <summary>
    /// Gets or sets the vehicle information extracted from the statement.
    /// </summary>
    public StandardBankPetrolCardVehicle Vehicle { get; set; } = null!;

    /// <summary>
    /// Gets or sets the usage totals extracted from the statement.
    /// </summary>
    public StandardBankPetrolCardUsage Usage { get; set; } = null!;

    /// <summary>
    /// Gets the transactions extracted from the statement.
    /// </summary>
    public ICollection<StandardBankPetrolCardTransaction> Transactions { get; set; } = [];
}
