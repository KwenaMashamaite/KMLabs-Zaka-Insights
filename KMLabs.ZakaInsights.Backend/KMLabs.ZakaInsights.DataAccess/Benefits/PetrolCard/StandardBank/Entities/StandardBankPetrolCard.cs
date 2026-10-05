using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;

/// <summary>
/// Represents a Standard Bank petrol card and its employer-funded monthly limit.
/// </summary>
public sealed class StandardBankPetrolCard
{
    /// <summary>
    /// Gets or sets the petrol-card identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the user who receives the petrol-card benefit.
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the recurring amount funded by the employer each month.
    /// </summary>
    [Encrypted]
    public decimal CompanyLimit { get; set; }

    /// <summary>
    /// Gets or sets when the petrol card was created.
    /// </summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// Gets or sets when the petrol card was last updated.
    /// </summary>
    public DateTime UpdatedAtUtc { get; set; }

    /// <summary>
    /// Gets the statements imported for the petrol card.
    /// </summary>
    public ICollection<StandardBankPetrolCardStatement> Statements { get; set; } = [];
}
