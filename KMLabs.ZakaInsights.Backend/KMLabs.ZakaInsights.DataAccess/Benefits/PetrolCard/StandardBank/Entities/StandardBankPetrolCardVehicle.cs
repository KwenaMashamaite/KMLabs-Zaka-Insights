namespace KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;

/// <summary>
/// Represents the vehicle information recorded on a Standard Bank petrol-card statement.
/// </summary>
public sealed class StandardBankPetrolCardVehicle
{
    /// <summary>
    /// Gets or sets the vehicle-information identifier.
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
    /// Gets or sets the vehicle description printed on the statement.
    /// </summary>
    public string VehicleDescription { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the vehicle registration number printed on the statement.
    /// </summary>
    public string RegistrationNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the opening odometer reading extracted from the statement.
    /// </summary>
    public int OpeningOdometer { get; set; }

    /// <summary>
    /// Gets or sets the closing odometer reading extracted from the statement.
    /// </summary>
    public int ClosingOdometer { get; set; }

    /// <summary>
    /// Gets or sets the distance travelled extracted from the statement.
    /// </summary>
    public int DistanceTravelledKilometres { get; set; }

    /// <summary>
    /// Gets or sets the tank capacity in litres extracted from the statement.
    /// </summary>
    public decimal TankCapacityLitres { get; set; }

    /// <summary>
    /// Gets or sets the fuel type printed on the statement.
    /// </summary>
    public string FuelType { get; set; } = string.Empty;
}
