namespace KMLabs.ZakaInsights.DTOs.Benefits;

/// <summary>
/// Represents an imported petrol-card statement and its provider-reported details.
/// </summary>
/// <param name="Id">The statement identifier.</param>
/// <param name="StatementMonth">The month represented by the statement.</param>
/// <param name="CompanyName">The company name printed on the statement.</param>
/// <param name="TotalAmount">The statement total reported by the provider.</param>
/// <param name="UploadedAtUtc">When the statement was imported.</param>
/// <param name="DocumentId">The retained source document identifier, when available.</param>
/// <param name="Vehicle">The vehicle information printed on the statement.</param>
/// <param name="Usage">The provider-reported fuel usage information.</param>
/// <param name="Transactions">Every row from the provider transaction table.</param>
public sealed record PetrolCardStatement(
    int Id,
    DateTime StatementMonth,
    string CompanyName,
    decimal TotalAmount,
    DateTime UploadedAtUtc,
    int? DocumentId,
    PetrolCardVehicle Vehicle,
    PetrolCardUsage Usage,
    IReadOnlyList<PetrolCardTransaction> Transactions);
