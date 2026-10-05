using AutoMapper;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Mapping;

/// <summary>
/// Maps parsed Standard Bank petrol-card documents to provider-owned persistence entities.
/// </summary>
public sealed class StandardBankPetrolCardMappingProfile : Profile
{
    /// <summary>
    /// Initializes the Standard Bank petrol-card import mappings.
    /// </summary>
    public StandardBankPetrolCardMappingProfile()
    {
        CreateMap<StandardBankPetrolCardImport, StandardBankPetrolCardStatement>()
            .ForMember(destination => destination.Id, options => options.Ignore())
            .ForMember(destination => destination.PetrolCardId, options => options.Ignore())
            .ForMember(destination => destination.PetrolCard, options => options.Ignore())
            .ForMember(destination => destination.DocumentId, options => options.Ignore())
            .ForMember(destination => destination.UploadedAtUtc, options => options.Ignore());

        CreateMap<StandardBankPetrolCardVehicleImport, StandardBankPetrolCardVehicle>()
            .ForMember(destination => destination.Id, options => options.Ignore())
            .ForMember(destination => destination.StatementId, options => options.Ignore())
            .ForMember(destination => destination.Statement, options => options.Ignore());

        CreateMap<StandardBankPetrolCardUsageImport, StandardBankPetrolCardUsage>()
            .ForMember(destination => destination.Id, options => options.Ignore())
            .ForMember(destination => destination.StatementId, options => options.Ignore())
            .ForMember(destination => destination.Statement, options => options.Ignore());

        CreateMap<StandardBankPetrolCardTransactionImport, StandardBankPetrolCardTransaction>()
            .ForMember(destination => destination.Id, options => options.Ignore())
            .ForMember(destination => destination.StatementId, options => options.Ignore())
            .ForMember(destination => destination.Statement, options => options.Ignore());
    }
}
