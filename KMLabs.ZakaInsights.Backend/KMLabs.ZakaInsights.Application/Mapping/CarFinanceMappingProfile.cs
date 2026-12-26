using AutoMapper;
using KMLabs.ZakaInsights.Application.Models.Loans.CarFinance;
using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Entities;
using KMLabs.ZakaInsights.DTOs.Loans.CarFinance;

namespace KMLabs.ZakaInsights.Application.Mapping;

/// <summary>Defines mappings from car finance persistence models to customer-facing finance contracts.</summary>
public sealed class CarFinanceMappingProfile : Profile
{
    /// <summary>Creates the mapping configuration for agreement summaries, statements and transactions, including masked account references.</summary>
    public CarFinanceMappingProfile()
    {
        CreateMap<CarFinanceStatement, ZInCarFinanceStatement>();
        CreateMap<CarFinanceTransaction, ZInCarFinanceTransaction>();
        CreateMap<CarFinanceAccountMappingSource, ZInCarFinanceAccount>()
            .ForCtorParam(nameof(ZInCarFinanceAccount.Id), option => option.MapFrom(source => source.Account.Id))
            .ForCtorParam(nameof(ZInCarFinanceAccount.Provider), option => option.MapFrom(source => source.Account.Provider))
            .ForCtorParam(nameof(ZInCarFinanceAccount.MaskedAccountNumber), option => option.MapFrom(source => Mask(source.Account.AccountNumber)));
    }

    private static string Mask(string number) => "•••• " + number[^Math.Min(number.Length, 4)..];
}
