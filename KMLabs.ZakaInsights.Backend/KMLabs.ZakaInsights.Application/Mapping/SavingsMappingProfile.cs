using AutoMapper;
using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Savings;
using SavingsGoalEntity = KMLabs.ZakaInsights.DataAccess.Savings.Entities.SavingsGoal;
using SavingsTargetEntity = KMLabs.ZakaInsights.DataAccess.Savings.Entities.SavingsTarget;

namespace KMLabs.ZakaInsights.Application.Mapping
{
    public sealed class SavingsMappingProfile : Profile
    {
        public SavingsMappingProfile()
        {
            CreateMap<SavingsGoalMappingSource, SavingsGoal>()
                .ForCtorParam(nameof(SavingsGoal.Id), options => options.MapFrom(source => source.Goal.Id))
                .ForCtorParam(nameof(SavingsGoal.AccountNumber), options => options.MapFrom(source => source.Goal.AccountNumber))
                .ForCtorParam(nameof(SavingsGoal.AccountName), options => options.MapFrom(source => GetAccountName(source.Goal.AccountNumber, source.SavingsAccounts)))
                .ForCtorParam(nameof(SavingsGoal.Name), options => options.MapFrom(source => source.Goal.Name))
                .ForCtorParam(nameof(SavingsGoal.Status), options => options.MapFrom(source => source.Goal.Status))
                .ForCtorParam(nameof(SavingsGoal.TargetAmount), options => options.MapFrom(source => source.Goal.TargetAmount))
                .ForCtorParam(nameof(SavingsGoal.SavedAmount), options => options.MapFrom(source => source.SavedAmount))
                .ForCtorParam(nameof(SavingsGoal.OpeningBalance), options => options.MapFrom(source => source.Goal.OpeningBalance))
                .ForCtorParam(nameof(SavingsGoal.ClosingBalance), options => options.MapFrom(source => source.Goal.ClosingBalance))
                .ForCtorParam(nameof(SavingsGoal.AllocationBudget), options => options.MapFrom(source => source.AllocationBudget))
                .ForCtorParam(nameof(SavingsGoal.AutoCommitAllocations), options => options.MapFrom(source => source.Goal.AutoCommitAllocations))
                .ForCtorParam(nameof(SavingsGoal.CreatedAtUtc), options => options.MapFrom(source => source.Goal.CreatedAtUtc))
                .ForCtorParam(nameof(SavingsGoal.CompletedAtUtc), options => options.MapFrom(source => source.Goal.CompletedAtUtc))
                .ForCtorParam(nameof(SavingsGoal.StartDate), options => options.MapFrom(source => source.Goal.StartDate))
                .ForCtorParam(nameof(SavingsGoal.TargetDate), options => options.MapFrom(source => source.Goal.TargetDate))
                .ForCtorParam(nameof(SavingsGoal.Targets), options => options.MapFrom(source => source.Targets));

            CreateMap<SavingsTargetMappingSource, SavingsTarget>()
                .ForCtorParam(nameof(SavingsTarget.Id), options => options.MapFrom(source => source.Target.Id))
                .ForCtorParam(nameof(SavingsTarget.GoalId), options => options.MapFrom(source => source.Target.GoalId))
                .ForCtorParam(nameof(SavingsTarget.AccountNumber), options => options.MapFrom(source => source.AccountNumber))
                .ForCtorParam(nameof(SavingsTarget.AccountName), options => options.MapFrom(source => GetAccountName(source.AccountNumber, source.SavingsAccounts)))
                .ForCtorParam(nameof(SavingsTarget.Name), options => options.MapFrom(source => source.Target.Name))
                .ForCtorParam(nameof(SavingsTarget.TargetAmount), options => options.MapFrom(source => source.Target.TargetAmount))
                .ForCtorParam(nameof(SavingsTarget.SavedAmount), options => options.MapFrom(source => source.SavedAmount))
                .ForCtorParam(nameof(SavingsTarget.CreatedAtUtc), options => options.MapFrom(source => source.Target.CreatedAtUtc))
                .ForCtorParam(nameof(SavingsTarget.TargetDate), options => options.MapFrom(source => source.Target.TargetDate));
        }

        private static string GetAccountName(
            string accountNumber,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts)
        {
            return savingsAccounts.TryGetValue(accountNumber, out var account)
                ? account.DisplayName
                : accountNumber;
        }
    }

    internal sealed record SavingsGoalMappingSource(
        SavingsGoalEntity Goal,
        decimal SavedAmount,
        decimal AllocationBudget,
        IReadOnlyList<SavingsTarget> Targets,
        IReadOnlyDictionary<string, SavingsAccountInfo> SavingsAccounts);

    internal sealed record SavingsTargetMappingSource(
        SavingsTargetEntity Target,
        string AccountNumber,
        decimal SavedAmount,
        IReadOnlyDictionary<string, SavingsAccountInfo> SavingsAccounts);
}
