using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;

namespace KMLabs.ZakaInsights.Application.Mapping;

/// <summary>
/// Combines provider identity with a Standard Bank petrol-card entity for projection.
/// </summary>
/// <param name="Provider">The provider display name supplied by the provider adapter.</param>
/// <param name="Card">The provider-owned petrol-card entity.</param>
internal sealed record StandardBankPetrolCardSource(
    string Provider,
    StandardBankPetrolCard Card);
