using AutoMapper;
using KMLabs.ZakaInsights.DTOs.Benefits;
using StatementEntity = KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities.StandardBankPetrolCardStatement;
using TransactionEntity = KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities.StandardBankPetrolCardTransaction;
using UsageEntity = KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities.StandardBankPetrolCardUsage;
using VehicleEntity = KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities.StandardBankPetrolCardVehicle;

namespace KMLabs.ZakaInsights.Application.Mapping;

/// <summary>
/// Provides mapping configuration for employer-provided benefits.
/// </summary>
public sealed class BenefitsMappingProfile : Profile
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BenefitsMappingProfile"/> class.
    /// </summary>
    public BenefitsMappingProfile()
    {
        CreateMap<TransactionEntity, PetrolCardTransaction>();
        CreateMap<VehicleEntity, PetrolCardVehicle>();
        CreateMap<UsageEntity, PetrolCardUsage>();
        CreateMap<StatementEntity, PetrolCardStatement>();
        CreateMap<StandardBankPetrolCardSource, PetrolCardBenefit>()
            .ForCtorParam(nameof(PetrolCardBenefit.Id), options => options.MapFrom(source => source.Card.Id))
            .ForCtorParam(nameof(PetrolCardBenefit.Provider), options => options.MapFrom(source => source.Provider))
            .ForCtorParam(nameof(PetrolCardBenefit.CompanyLimit), options => options.MapFrom(source => source.Card.CompanyLimit))
            .ForCtorParam(nameof(PetrolCardBenefit.Statements), options => options.MapFrom(source => source.Card.Statements));
    }
}
