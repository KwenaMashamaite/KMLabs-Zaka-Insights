using AutoMapper;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Banking.Discovery;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;
using CapitecTransactionEntity = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.Transaction;
using DiscoveryTransactionEntity = KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities.DiscoveryTransaction;
using CapitecOverrideHistoryEntity = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.TransactionOverrideHistory;
using DiscoveryOverrideHistoryEntity = KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities.DiscoveryTransactionOverrideHistory;
using CapitecCategoryOverrideRuleEntity = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.TransactionCategoryOverrideRule;
using DiscoveryCategoryOverrideRuleEntity = KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities.DiscoveryTransactionCategoryOverrideRule;
using CapitecNameRuleEntity = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.TransactionNameRule;
using DiscoveryNameRuleEntity = KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities.DiscoveryTransactionNameRule;
using TransferRuleEntity = KMLabs.ZakaInsights.DataAccess.Transfers.Entities.TransferRule;
using SystemTransferRuleEntity = KMLabs.ZakaInsights.DataAccess.Transfers.Entities.SystemTransferRule;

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
                .ForCtorParam(nameof(ZInAccount.StatementMonths), options => options.MapFrom(source => source.Account.StatementMonths ?? Array.Empty<DateTime>()))
                .ForCtorParam(nameof(ZInAccount.StatementHistory), options => options.MapFrom(source => source.Account.StatementHistory ?? Array.Empty<StatementHistoryItem>()))
                .ForMember(destination => destination.StatementCoverage, options => options.MapFrom(source => source.Account.StatementCoverage));

            CreateMap<StatementHistoryItem, ZInStatementHistory>();

            CreateMap<CapitecBankTransaction, ZInTransaction>()
                .ForCtorParam(nameof(ZInTransaction.Provider), options => options.MapFrom(_ => FinancialProviders.Capitec.Key))
                .ForCtorParam(nameof(ZInTransaction.OriginalDescription), options => options.MapFrom(source => source.OriginalDescription))
                .ForCtorParam(nameof(ZInTransaction.DescriptionOverride), options => options.MapFrom(source => source.DescriptionOverride))
                .ForCtorParam(nameof(ZInTransaction.Category), options => options.MapFrom(source => source.Classification))
                .ForCtorParam(nameof(ZInTransaction.OriginalCategory), options => options.MapFrom(source => source.OriginalClassification))
                .ForCtorParam(nameof(ZInTransaction.CategoryOverride), options => options.MapFrom(source => source.ClassificationOverride))
                .ForCtorParam(nameof(ZInTransaction.MoneyOut), options => options.MapFrom(source => Absolute(source.MoneyOut)))
                .ForCtorParam(
                    nameof(ZInTransaction.Fee),
                    options => options.MapFrom(source =>
                        source.ParentTransactionId.HasValue
                            ? (decimal?)null
                            : Absolute(source.Fee)))
                .ForCtorParam(nameof(ZInTransaction.Balance), options => options.MapFrom(source => source.ParentTransactionId.HasValue ? (decimal?)null : source.Balance))
                .ForCtorParam(nameof(ZInTransaction.CardReference), options => options.MapFrom(_ => (string?)null))
                .ForCtorParam(nameof(ZInTransaction.ImportSource), options => options.MapFrom(_ => (string?)null));

            CreateMap<DiscoveryBankTransaction, ZInTransaction>()
                .ForCtorParam(nameof(ZInTransaction.Provider), options => options.MapFrom(_ => FinancialProviders.Discovery.Key))
                .ForCtorParam(nameof(ZInTransaction.Description), options => options.MapFrom(source => source.Details))
                .ForCtorParam(nameof(ZInTransaction.OriginalDescription), options => options.MapFrom(source => source.OriginalDetails))
                .ForCtorParam(nameof(ZInTransaction.DescriptionOverride), options => options.MapFrom(source => source.DetailsOverride))
                .ForCtorParam(nameof(ZInTransaction.Category), options => options.MapFrom(source => source.Type))
                .ForCtorParam(nameof(ZInTransaction.OriginalCategory), options => options.MapFrom(source => source.OriginalType))
                .ForCtorParam(nameof(ZInTransaction.CategoryOverride), options => options.MapFrom(source => source.TypeOverride))
                .ForCtorParam(nameof(ZInTransaction.MoneyIn), options => options.MapFrom(source => source.IsCredit ? source.Amount : (decimal?)null))
                .ForCtorParam(nameof(ZInTransaction.MoneyOut), options => options.MapFrom(source => source.IsCredit ? (decimal?)null : source.Amount))
                .ForCtorParam(nameof(ZInTransaction.Fee), options => options.MapFrom(_ => (decimal?)null))
                .ForCtorParam(nameof(ZInTransaction.Balance), options => options.MapFrom(_ => (decimal?)null))
                .ForCtorParam(nameof(ZInTransaction.CardReference), options => options.MapFrom(source => source.CardNumberMasked));

            CreateMap<CapitecTransactionEntity, CapitecBankTransaction>()
                .ForCtorParam(nameof(CapitecBankTransaction.AccountNumber), options => options.MapFrom(source => source.Statement.Account.AccountNumber))
                .ForCtorParam(nameof(CapitecBankTransaction.Description), options => options.MapFrom(source => source.DescriptionOverride ?? source.Description))
                .ForCtorParam(nameof(CapitecBankTransaction.OriginalDescription), options => options.MapFrom(source => source.Description))
                .ForCtorParam(nameof(CapitecBankTransaction.DescriptionOverride), options => options.MapFrom(source => source.DescriptionOverride))
                .ForCtorParam(nameof(CapitecBankTransaction.Classification), options => options.MapFrom(source => source.CategoryOverride ?? source.Classification.Name))
                .ForCtorParam(nameof(CapitecBankTransaction.OriginalClassification), options => options.MapFrom(source => source.Classification.Name))
                .ForCtorParam(nameof(CapitecBankTransaction.ClassificationOverride), options => options.MapFrom(source => source.CategoryOverride))
                .ForMember(nameof(CapitecBankTransaction.NameOverride), options => options.MapFrom(source => source.NameOverride))
                .ForMember(nameof(CapitecBankTransaction.IsSplitParent), options => options.MapFrom(source => source.SplitTransactions.Count != 0));

            CreateMap<DiscoveryTransactionEntity, DiscoveryBankTransaction>()
                .ForCtorParam(nameof(DiscoveryBankTransaction.AccountNumber), options => options.MapFrom(source => source.Statement.Account.AccountNumber))
                .ForCtorParam(nameof(DiscoveryBankTransaction.Type), options => options.MapFrom(source => source.TypeOverride ?? source.Type))
                .ForCtorParam(nameof(DiscoveryBankTransaction.OriginalType), options => options.MapFrom(source => source.Type))
                .ForCtorParam(nameof(DiscoveryBankTransaction.TypeOverride), options => options.MapFrom(source => source.TypeOverride))
                .ForCtorParam(nameof(DiscoveryBankTransaction.Details), options => options.MapFrom(source => source.DetailsOverride ?? source.Details))
                .ForCtorParam(nameof(DiscoveryBankTransaction.OriginalDetails), options => options.MapFrom(source => source.Details))
                .ForCtorParam(nameof(DiscoveryBankTransaction.DetailsOverride), options => options.MapFrom(source => source.DetailsOverride))
                .ForMember(nameof(DiscoveryBankTransaction.NameOverride), options => options.MapFrom(source => source.NameOverride))
                .ForCtorParam(nameof(DiscoveryBankTransaction.ImportSource), options => options.MapFrom(source => source.ImportSource.ToString()))
                .ForMember(nameof(DiscoveryBankTransaction.IsSplitParent), options => options.MapFrom(source => source.SplitTransactions.Count != 0));

            CreateMap<CapitecOverrideHistoryEntity, ZInTransactionOverrideHistoryEntry>();
            CreateMap<DiscoveryOverrideHistoryEntity, ZInTransactionOverrideHistoryEntry>();

            CreateMap<CapitecCategoryOverrideRuleEntity, ZInTransactionOverrideRule>()
                .ForCtorParam(nameof(ZInTransactionOverrideRule.Provider), options => options.MapFrom(_ => FinancialProviders.Capitec.Key));
            CreateMap<DiscoveryCategoryOverrideRuleEntity, ZInTransactionOverrideRule>()
                .ForCtorParam(nameof(ZInTransactionOverrideRule.Provider), options => options.MapFrom(_ => FinancialProviders.Discovery.Key));

            CreateMap<CapitecNameRuleEntity, ZInTransactionNameRule>()
                .ForCtorParam(nameof(ZInTransactionNameRule.Provider), options => options.MapFrom(_ => FinancialProviders.Capitec.Key));
            CreateMap<DiscoveryNameRuleEntity, ZInTransactionNameRule>()
                .ForCtorParam(nameof(ZInTransactionNameRule.Provider), options => options.MapFrom(_ => FinancialProviders.Discovery.Key));

            CreateMap<TransferRuleEntity, ZInTransferRule>();
            CreateMap<SystemTransferRuleEntity, ZInSystemTransferRule>()
                .ForCtorParam(nameof(ZInSystemTransferRule.IsEnabled), options => options.MapFrom(_ => false));

            CreateMap<BankCreditUtilizationInfo, ZInCreditUtilization>()
                .ConvertUsing(MapCreditUtilization);
        }

        private static decimal? Absolute(decimal? value)
        {
            return value.HasValue ? Math.Abs(value.Value) : null;
        }

        private static ZInAccountKind GetAccountKind(KMLabs.ZakaInsights.DTOs.Banking.Common.BankAccountInfo account)
        {
            if (account.AccountType.Contains("saving", StringComparison.OrdinalIgnoreCase))
                return ZInAccountKind.Savings;

            return account.AccountType.Contains("credit", StringComparison.OrdinalIgnoreCase)
                ? ZInAccountKind.Credit
                : ZInAccountKind.Transactional;
        }

        private static ZInCreditUtilization MapCreditUtilization(
            BankCreditUtilizationInfo source,
            ZInCreditUtilization _,
            ResolutionContext context)
        {
            var targetAmount = source.TargetPercent.HasValue
                ? source.CreditLimit * source.TargetPercent.Value / 100m
                : (decimal?)null;

            return new ZInCreditUtilization(
                source.CreditLimit,
                source.TargetPercent,
                source.Points.Select(point =>
                {
                    var creditLimit = point.CreditLimit ?? source.CreditLimit;
                    var pointTargetAmount = source.TargetPercent.HasValue
                        ? creditLimit * source.TargetPercent.Value / 100m
                        : targetAmount;

                    return new ZInCreditUtilizationPoint(
                        point.Date,
                        point.UtilizedAmount,
                        creditLimit,
                        pointTargetAmount);
                }).ToList());
        }
    }
}
