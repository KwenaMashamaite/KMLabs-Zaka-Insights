using AutoMapper;
using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Entities;
using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Providers.Volkswagen.Mapping;

/// <summary>Maps the parsed provider statement to its persisted finance records.</summary>
public sealed class VolkswagenCarFinanceMappingProfile : Profile
{
    /// <summary>Creates the mappings from parsed Volkswagen finance statements and transactions to their persistence entities.</summary>
    public VolkswagenCarFinanceMappingProfile()
    {
        CreateMap<CarFinanceStatementImport, CarFinanceStatement>()
            .ForMember(destination => destination.Id, options => options.Ignore())
            .ForMember(destination => destination.AccountId, options => options.Ignore())
            .ForMember(destination => destination.Account, options => options.Ignore())
            .ForMember(destination => destination.DocumentId, options => options.Ignore())
            .ForMember(destination => destination.UploadedAtUtc, options => options.Ignore());
        CreateMap<CarFinanceTransactionImport, CarFinanceTransaction>()
            .ForMember(destination => destination.Id, options => options.Ignore())
            .ForMember(destination => destination.StatementId, options => options.Ignore())
            .ForMember(destination => destination.Statement, options => options.Ignore())
            .ForMember(destination => destination.Sequence, options => options.Ignore());
    }
}
