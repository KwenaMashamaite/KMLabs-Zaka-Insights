using AutoMapper;
using KMLabs.ZakaInsights.Application.Models.Loans.CreditCards;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DTOs.Loans.CreditCards;
using CreditCardAccountEntity = KMLabs.ZakaInsights.DataAccess.Loans.CreditCards.Entities.CreditCardAccount;

namespace KMLabs.ZakaInsights.Application.Mapping
{
    /// <summary>
    /// Defines mappings from persisted credit-card projections to customer-facing contracts.
    /// </summary>
    public sealed class CreditCardMappingProfile : Profile
    {
        /// <summary>
        /// Creates the credit-card mapping configuration.
        /// </summary>
        public CreditCardMappingProfile()
        {
            CreateMap<CreditCardAccountEntity, ZInCreditCard>()
                .ForCtorParam(nameof(ZInCreditCard.Provider), options => options.MapFrom(source => source.Provider))
                .ForCtorParam(nameof(ZInCreditCard.ProviderName), options => options.MapFrom(source => GetProviderName(source.Provider)))
                .ForCtorParam(nameof(ZInCreditCard.AccountName), options => options.MapFrom(source => source.AccountName))
                .ForCtorParam(nameof(ZInCreditCard.MaskedAccountNumber), options => options.MapFrom(source => MaskAccountNumber(source.AccountNumber)))
                .ForCtorParam(nameof(ZInCreditCard.CreditLimit), options => options.MapFrom(source => source.CreditLimit))
                .ForCtorParam(nameof(ZInCreditCard.AmountOwed), options => options.MapFrom(source => source.AmountOwed))
                .ForCtorParam(nameof(ZInCreditCard.AvailableCredit), options => options.MapFrom(source => source.AvailableCredit))
                .ForCtorParam(nameof(ZInCreditCard.UtilizationPercent), options => options.MapFrom(source => source.UtilizationPercent))
                .ForCtorParam(nameof(ZInCreditCard.DataThrough), options => options.MapFrom(source => source.DataThrough));

            CreateMap<CreditCardOverviewMappingSource, ZInCreditCardOverview>()
                .ForCtorParam(nameof(ZInCreditCardOverview.CombinedCreditLimit), options => options.MapFrom(source => source.CombinedCreditLimit))
                .ForCtorParam(nameof(ZInCreditCardOverview.TotalOwed), options => options.MapFrom(source => source.TotalOwed))
                .ForCtorParam(nameof(ZInCreditCardOverview.AvailableCredit), options => options.MapFrom(source => source.AvailableCredit))
                .ForCtorParam(nameof(ZInCreditCardOverview.OverallUtilizationPercent), options => options.MapFrom(source => source.OverallUtilizationPercent))
                .ForCtorParam(nameof(ZInCreditCardOverview.CreditCards), options => options.MapFrom(source => source.CreditCards));

            CreateMap<CreditCardProjection, CreditCardAccountEntity>()
                .ForMember(destination => destination.Id, options => options.Ignore());
        }

        private static string GetProviderName(string provider)
        {
            return FinancialProviders.Resolve(provider)?.DisplayName ?? provider;
        }

        private static string MaskAccountNumber(string accountNumber)
        {
            var suffix = accountNumber.Length <= 4
                ? accountNumber
                : accountNumber[^4..];

            return $"•••• {suffix}";
        }
    }
}
