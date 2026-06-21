using AutoMapper;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Banking.Discovery;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;

namespace KMLabs.ZakaInsights.Application.Mapping
{
    public sealed class FinancialMappingProfile : Profile
    {
        public FinancialMappingProfile()
        {
            CreateMap<ProviderAccountSource, ZInAccount>()
                .ForCtorParam(nameof(ZInAccount.Provider), options => options.MapFrom(source => source.Provider))
                .ForCtorParam(nameof(ZInAccount.AccountNumber), options => options.MapFrom(source => source.Account.AccountNumber))
                .ForCtorParam(nameof(ZInAccount.AccountType), options => options.MapFrom(source => source.Account.AccountType))
                .ForCtorParam(nameof(ZInAccount.Name), options => options.MapFrom(source => source.Account.Name))
                .ForCtorParam(nameof(ZInAccount.IsSavingsAccount), options => options.MapFrom(source => source.Account.IsSavingsAccount))
                .ForCtorParam(nameof(ZInAccount.SavingsName), options => options.MapFrom(source => source.Account.SavingsName));

            CreateMap<CapitecBankTransaction, ZInTransaction>()
                .ForCtorParam(nameof(ZInTransaction.Provider), options => options.MapFrom(_ => FinancialProviders.Capitec.Key))
                .ForCtorParam(nameof(ZInTransaction.Category), options => options.MapFrom(source => source.Classification))
                .ForCtorParam(nameof(ZInTransaction.MoneyOut), options => options.MapFrom(source => Absolute(source.MoneyOut)))
                .ForCtorParam(nameof(ZInTransaction.Fee), options => options.MapFrom(source => Absolute(source.Fee)))
                .ForCtorParam(nameof(ZInTransaction.CardReference), options => options.MapFrom(_ => (string?)null))
                .ForCtorParam(nameof(ZInTransaction.ImportSource), options => options.MapFrom(_ => (string?)null));

            CreateMap<DiscoveryBankTransaction, ZInTransaction>()
                .ForCtorParam(nameof(ZInTransaction.Provider), options => options.MapFrom(_ => FinancialProviders.Discovery.Key))
                .ForCtorParam(nameof(ZInTransaction.Description), options => options.MapFrom(source => source.Details))
                .ForCtorParam(nameof(ZInTransaction.Category), options => options.MapFrom(source => source.Type))
                .ForCtorParam(nameof(ZInTransaction.MoneyIn), options => options.MapFrom(source => source.IsCredit ? source.Amount : (decimal?)null))
                .ForCtorParam(nameof(ZInTransaction.MoneyOut), options => options.MapFrom(source => source.IsCredit ? (decimal?)null : source.Amount))
                .ForCtorParam(nameof(ZInTransaction.Fee), options => options.MapFrom(_ => (decimal?)null))
                .ForCtorParam(nameof(ZInTransaction.Balance), options => options.MapFrom(_ => (decimal?)null))
                .ForCtorParam(nameof(ZInTransaction.CardReference), options => options.MapFrom(source => source.CardNumberMasked));
        }

        private static decimal? Absolute(decimal? value)
        {
            return value.HasValue ? Math.Abs(value.Value) : null;
        }
    }
}
