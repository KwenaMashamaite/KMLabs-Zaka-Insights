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
                .ForCtorParam(nameof(ZInAccount.Kind), options => options.MapFrom(source => GetAccountKind(source.Account)))
                .ForCtorParam(nameof(ZInAccount.Name), options => options.MapFrom(source => source.Account.Name))
                .ForCtorParam(nameof(ZInAccount.IsSavingsAccount), options => options.MapFrom(source => source.Account.IsSavingsAccount))
                .ForCtorParam(nameof(ZInAccount.SavingsName), options => options.MapFrom(source => source.Account.SavingsName))
                .ForCtorParam(nameof(ZInAccount.CurrentBalance), options => options.MapFrom(source => source.Account.CurrentBalance))
                .ForCtorParam(nameof(ZInAccount.OpeningBalance), options => options.MapFrom(source => source.Account.OpeningBalance))
                .ForCtorParam(nameof(ZInAccount.AvailableBalance), options => options.MapFrom(source => source.Account.AvailableBalance))
                .ForCtorParam(nameof(ZInAccount.StatementFromDate), options => options.MapFrom(source => source.Account.StatementFromDate))
                .ForCtorParam(nameof(ZInAccount.StatementToDate), options => options.MapFrom(source => source.Account.StatementToDate))
                .ForCtorParam(nameof(ZInAccount.CreditLimit), options => options.MapFrom(source => source.Account.CreditLimit))
                .ForCtorParam(nameof(ZInAccount.MinimumAmountDue), options => options.MapFrom(source => source.Account.MinimumAmountDue))
                .ForCtorParam(nameof(ZInAccount.FullPaymentDue), options => options.MapFrom(source => source.Account.FullPaymentDue))
                .ForCtorParam(nameof(ZInAccount.PaymentDate), options => options.MapFrom(source => source.Account.PaymentDate))
                .ForCtorParam(nameof(ZInAccount.NoticePeriodDays), options => options.MapFrom(source => source.Account.NoticePeriodDays))
                .ForCtorParam(nameof(ZInAccount.CreditInterestRatePercent), options => options.MapFrom(source => source.Account.CreditInterestRatePercent))
                .ForCtorParam(nameof(ZInAccount.StatementMonths), options => options.MapFrom(source => source.Account.StatementMonths ?? Array.Empty<DateTime>()));

            CreateMap<CapitecBankTransaction, ZInTransaction>()
                .ForCtorParam(nameof(ZInTransaction.Provider), options => options.MapFrom(_ => FinancialProviders.Capitec.Key))
                .ForCtorParam(nameof(ZInTransaction.OriginalDescription), options => options.MapFrom(source => source.OriginalDescription))
                .ForCtorParam(nameof(ZInTransaction.DescriptionOverride), options => options.MapFrom(source => source.DescriptionOverride))
                .ForCtorParam(nameof(ZInTransaction.Category), options => options.MapFrom(source => source.Classification))
                .ForCtorParam(nameof(ZInTransaction.MoneyOut), options => options.MapFrom(source => Absolute(source.MoneyOut)))
                .ForCtorParam(nameof(ZInTransaction.Fee), options => options.MapFrom(source => Absolute(source.Fee)))
                .ForCtorParam(nameof(ZInTransaction.CardReference), options => options.MapFrom(_ => (string?)null))
                .ForCtorParam(nameof(ZInTransaction.ImportSource), options => options.MapFrom(_ => (string?)null));

            CreateMap<DiscoveryBankTransaction, ZInTransaction>()
                .ForCtorParam(nameof(ZInTransaction.Provider), options => options.MapFrom(_ => FinancialProviders.Discovery.Key))
                .ForCtorParam(nameof(ZInTransaction.Description), options => options.MapFrom(source => source.Details))
                .ForCtorParam(nameof(ZInTransaction.OriginalDescription), options => options.MapFrom(source => source.OriginalDetails))
                .ForCtorParam(nameof(ZInTransaction.DescriptionOverride), options => options.MapFrom(source => source.DetailsOverride))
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

        private static ZInAccountKind GetAccountKind(KMLabs.ZakaInsights.DTOs.Banking.Common.BankAccountInfo account)
        {
            if (account.IsSavingsAccount || account.AccountType.Contains("saving", StringComparison.OrdinalIgnoreCase))
                return ZInAccountKind.Savings;

            return account.AccountType.Contains("credit", StringComparison.OrdinalIgnoreCase)
                ? ZInAccountKind.Credit
                : ZInAccountKind.Transactional;
        }
    }
}
