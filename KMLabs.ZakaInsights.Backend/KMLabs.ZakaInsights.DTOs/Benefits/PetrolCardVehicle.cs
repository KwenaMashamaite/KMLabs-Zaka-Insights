namespace KMLabs.ZakaInsights.DTOs.Benefits;

/// <summary>
/// Represents vehicle information printed on a petrol-card statement.
/// </summary>
public sealed record PetrolCardVehicle(
    string VehicleDescription,
    string RegistrationNumber,
    int OpeningOdometer,
    int ClosingOdometer,
    int DistanceTravelledKilometres,
    decimal TankCapacityLitres,
    string FuelType);
