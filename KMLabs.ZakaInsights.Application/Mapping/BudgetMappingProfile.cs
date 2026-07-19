using AutoMapper;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Rules;
using BudgetItemEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetItem;
using BudgetRuleEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetRule;
using BudgetEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.Budget;
using EntityDescriptionMatchType = KMLabs.ZakaInsights.DataAccess.Rules.DescriptionMatchType;

namespace KMLabs.ZakaInsights.Application.Mapping
{
    public sealed class BudgetMappingProfile : Profile
    {
        public BudgetMappingProfile()
        {
            CreateMap<BudgetRuleEntity, BudgetRule>()
                .ForCtorParam(nameof(BudgetRule.DescriptionMatchType), options => options.MapFrom(source => ToContractMatchType(source.DescriptionMatchType)));

            CreateMap<BudgetItemMappingSource, BudgetItem>()
                .ForCtorParam(nameof(BudgetItem.Id), options => options.MapFrom(source => source.BudgetItem.Id))
                .ForCtorParam(nameof(BudgetItem.Name), options => options.MapFrom(source => source.Name))
                .ForCtorParam(nameof(BudgetItem.Icon), options => options.MapFrom(source => GetBudgetIcon(source.BudgetItem.Icon)))
                .ForCtorParam(nameof(BudgetItem.Amount), options => options.MapFrom(source => source.BudgetAmount))
                .ForCtorParam(nameof(BudgetItem.IsSystemGenerated), options => options.MapFrom(source => source.BudgetItem.IsSystemGenerated))
                .ForCtorParam(nameof(BudgetItem.IsRecurring), options => options.MapFrom(source => source.BudgetItem.IsRecurring))
                .ForCtorParam(nameof(BudgetItem.IsMinimumAmount), options => options.MapFrom(source => source.BudgetItem.IsMinimumAmount))
                .ForCtorParam(nameof(BudgetItem.IsComponent), options => options.MapFrom(source => source.IsComponent))
                .ForCtorParam(nameof(BudgetItem.ParentBudgetItemId), options => options.MapFrom(source => source.ParentBudgetItemId))
                .ForCtorParam(nameof(BudgetItem.ParentBudgetItemName), options => options.MapFrom(source => source.ParentBudgetItemName))
                .ForCtorParam(nameof(BudgetItem.ParentBudgetItemAmount), options => options.MapFrom(source => source.ParentBudgetItemAmount))
                .ForCtorParam(nameof(BudgetItem.ParentBudgetItemSpentAmount), options => options.MapFrom(source => source.ParentBudgetItemSpentAmount))
                .ForCtorParam(nameof(BudgetItem.BudgetId), options => options.MapFrom(source => source.BudgetItem.BudgetId))
                .ForCtorParam(nameof(BudgetItem.BudgetMonth), options => options.MapFrom(source => source.BudgetItem.BudgetMonth))
                .ForCtorParam(nameof(BudgetItem.BudgetAmount), options => options.MapFrom(source => source.BudgetItem.Budget == null ? null : (decimal?)source.BudgetItem.Budget.Amount))
                .ForCtorParam(nameof(BudgetItem.BudgetAllocatedAmount), options => options.MapFrom(source => source.BudgetAllocatedAmount))
                .ForCtorParam(nameof(BudgetItem.BudgetAvailableAmount), options => options.MapFrom(source => source.BudgetAvailableAmount))
                .ForCtorParam(nameof(BudgetItem.FromDate), options => options.MapFrom(source => source.BudgetItem.FromDate))
                .ForCtorParam(nameof(BudgetItem.ToDate), options => options.MapFrom(source => source.BudgetItem.ToDate))
                .ForCtorParam(nameof(BudgetItem.SpentAmount), options => options.MapFrom(source => source.SpentAmount))
                .ForCtorParam(nameof(BudgetItem.RemainingAmount), options => options.MapFrom(source => source.BudgetAmount - source.SpentAmount))
                .ForCtorParam(nameof(BudgetItem.TransactionCount), options => options.MapFrom(source => source.TransactionCount))
                .ForCtorParam(nameof(BudgetItem.CreatedAtUtc), options => options.MapFrom(source => source.BudgetItem.CreatedAtUtc))
                .ForCtorParam(nameof(BudgetItem.TransactionCategoryId), options => options.MapFrom(source => source.BudgetItem.TransactionCategoryId))
                .ForCtorParam(nameof(BudgetItem.TransactionCategoryName), options => options.MapFrom(source => source.BudgetItem.TransactionCategoryName))
                .ForCtorParam(nameof(BudgetItem.Rules), options => options.MapFrom(source => source.Rules))
                .ForCtorParam(nameof(BudgetItem.Components), options => options.MapFrom(source => source.Components));

            CreateMap<BudgetMappingSource, Budget>()
                .ForCtorParam(nameof(Budget.Id), options => options.MapFrom(source => source.Budget.Id))
                .ForCtorParam(nameof(Budget.Amount), options => options.MapFrom(source => source.Budget.Amount))
                .ForCtorParam(nameof(Budget.PayDay), options => options.MapFrom(source => source.Budget.PayDay))
                .ForCtorParam(nameof(Budget.FromMonth), options => options.MapFrom(source => source.Budget.FromMonth))
                .ForCtorParam(nameof(Budget.ToMonth), options => options.MapFrom(source => source.Budget.ToMonth))
                .ForCtorParam(nameof(Budget.IsCommitted), options => options.MapFrom(source => source.Budget.IsCommitted))
                .ForCtorParam(nameof(Budget.IsFinalized), options => options.MapFrom(source => source.Budget.IsFinalized))
                .ForCtorParam(nameof(Budget.Month), options => options.MapFrom(source => source.Month))
                .ForCtorParam(nameof(Budget.PeriodStartDate), options => options.MapFrom(source => source.PeriodStartDate))
                .ForCtorParam(nameof(Budget.PeriodEndDate), options => options.MapFrom(source => source.PeriodEndDate))
                .ForCtorParam(nameof(Budget.AllocatedAmount), options => options.MapFrom(source => source.AllocatedAmount))
                .ForCtorParam(nameof(Budget.AvailableAmount), options => options.MapFrom(source => source.AvailableAmount))
                .ForCtorParam(nameof(Budget.BudgetItemCount), options => options.MapFrom(source => source.BudgetItemCount));

            CreateMap<BudgetComponentMappingSource, BudgetComponent>()
                .ForCtorParam(nameof(BudgetComponent.BudgetItemId), options => options.MapFrom(source => source.BudgetItem.Id))
                .ForCtorParam(nameof(BudgetComponent.Name), options => options.MapFrom(source => source.BudgetItem.Name))
                .ForCtorParam(nameof(BudgetComponent.Amount), options => options.MapFrom(source => source.BudgetItem.Amount))
                .ForCtorParam(nameof(BudgetComponent.SpentAmount), options => options.MapFrom(source => source.SpentAmount))
                .ForCtorParam(nameof(BudgetComponent.TransactionCount), options => options.MapFrom(source => source.TransactionCount))
                .ForCtorParam(nameof(BudgetComponent.IsExcluded), options => options.MapFrom(source => source.IsExcluded));
        }

        private static DescriptionMatchType? ToContractMatchType(EntityDescriptionMatchType? matchType)
        {
            return matchType switch
            {
                EntityDescriptionMatchType.Equals => DescriptionMatchType.Equals,
                EntityDescriptionMatchType.Contains => DescriptionMatchType.Contains,
                EntityDescriptionMatchType.NotContains => DescriptionMatchType.NotContains,
                null => null,
                _ => throw new InvalidOperationException("Unsupported description match type.")
            };
        }

        private static string GetBudgetIcon(string? icon)
        {
            return string.IsNullOrWhiteSpace(icon)
                ? "budget"
                : icon.Trim();
        }
    }

    internal sealed record BudgetItemMappingSource(
        BudgetItemEntity BudgetItem,
        string Name,
        decimal BudgetAmount,
        bool IsComponent,
        int? ParentBudgetItemId,
        string? ParentBudgetItemName,
        decimal? ParentBudgetItemAmount,
        decimal? ParentBudgetItemSpentAmount,
        decimal? BudgetAllocatedAmount,
        decimal? BudgetAvailableAmount,
        decimal SpentAmount,
        int TransactionCount,
        IReadOnlyList<BudgetRule> Rules,
        IReadOnlyList<BudgetComponent> Components);

    internal sealed record BudgetMappingSource(
        BudgetEntity Budget,
        DateTime Month,
        DateTime PeriodStartDate,
        DateTime PeriodEndDate,
        decimal AllocatedAmount,
        decimal AvailableAmount,
        int BudgetItemCount);

    internal sealed record BudgetComponentMappingSource(
        BudgetItemEntity BudgetItem,
        decimal SpentAmount,
        int TransactionCount,
        bool IsExcluded);
}
