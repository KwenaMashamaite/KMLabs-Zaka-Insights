namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Models;

/// <summary>
/// Contains vehicle values parsed from a Standard Bank petrol-card statement.
/// </summary>
internal sealed class StandardBankPetrolCardVehicleImport
{
    /// <summary>Gets or initializes the vehicle description.</summary>
    public string VehicleDescription { get; init; } = string.Empty;

    /// <summary>Gets or initializes the registration number.</summary>
    public string RegistrationNumber { get; init; } = string.Empty;

    /// <summary>Gets or initializes the opening odometer reading.</summary>
    public int OpeningOdometer { get; init; }

    /// <summary>Gets or initializes the closing odometer reading.</summary>
    public int ClosingOdometer { get; init; }

    /// <summary>Gets or initializes the distance travelled in kilometres.</summary>
    public int DistanceTravelledKilometres { get; init; }

    /// <summary>Gets or initializes the tank capacity in litres.</summary>
    public decimal TankCapacityLitres { get; init; }

    /// <summary>Gets or initializes the fuel type.</summary>
    public string FuelType { get; init; } = string.Empty;
}
