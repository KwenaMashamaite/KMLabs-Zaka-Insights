using AutoMapper;
using KMLabs.ZakaInsights.DTOs.Budgets;
using KMLabs.ZakaInsights.DTOs.Rules;
using BudgetEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.Budget;
using BudgetRuleEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetRule;
using BudgetSalaryEntity = KMLabs.ZakaInsights.DataAccess.Budgets.Entities.BudgetSalary;
using EntityDescriptionMatchType = KMLabs.ZakaInsights.DataAccess.Rules.DescriptionMatchType;

namespace KMLabs.ZakaInsights.Application.Mapping
{
    public sealed class BudgetMappingProfile : Profile
    {
        public BudgetMappingProfile()
        {
            CreateMap<BudgetRuleEntity, BudgetRule>()
                .ForCtorParam(nameof(BudgetRule.DescriptionMatchType), options => options.MapFrom(source => ToContractMatchType(source.DescriptionMatchType)));

            CreateMap<BudgetMappingSource, Budget>()
                .ForCtorParam(nameof(Budget.Id), options => options.MapFrom(source => source.Budget.Id))
                .ForCtorParam(nameof(Budget.Name), options => options.MapFrom(source => source.Name))
                .ForCtorParam(nameof(Budget.Icon), options => options.MapFrom(source => GetBudgetIcon(source.Budget.Icon)))
                .ForCtorParam(nameof(Budget.Amount), options => options.MapFrom(source => source.BudgetAmount))
                .ForCtorParam(nameof(Budget.IsSystemGenerated), options => options.MapFrom(source => source.Budget.IsSystemGenerated))
                .ForCtorParam(nameof(Budget.IsRecurring), options => options.MapFrom(source => source.Budget.IsRecurring))
                .ForCtorParam(nameof(Budget.IsComponent), options => options.MapFrom(source => source.IsComponent))
                .ForCtorParam(nameof(Budget.ParentBudgetId), options => options.MapFrom(source => source.ParentBudgetId))
                .ForCtorParam(nameof(Budget.ParentBudgetName), options => options.MapFrom(source => source.ParentBudgetName))
                .ForCtorParam(nameof(Budget.ParentBudgetAmount), options => options.MapFrom(source => source.ParentBudgetAmount))
                .ForCtorParam(nameof(Budget.ParentBudgetSpentAmount), options => options.MapFrom(source => source.ParentBudgetSpentAmount))
                .ForCtorParam(nameof(Budget.SalaryId), options => options.MapFrom(source => source.Budget.SalaryId))
                .ForCtorParam(nameof(Budget.SalaryMonth), options => options.MapFrom(source => source.Budget.SalaryMonth))
                .ForCtorParam(nameof(Budget.SalaryAmount), options => options.MapFrom(source => source.Budget.Salary == null ? null : (decimal?)source.Budget.Salary.Amount))
                .ForCtorParam(nameof(Budget.SalaryAllocatedAmount), options => options.MapFrom(source => source.SalaryAllocatedAmount))
                .ForCtorParam(nameof(Budget.SalaryAvailableAmount), options => options.MapFrom(source => source.SalaryAvailableAmount))
                .ForCtorParam(nameof(Budget.FromDate), options => options.MapFrom(source => source.Budget.FromDate))
                .ForCtorParam(nameof(Budget.ToDate), options => options.MapFrom(source => source.Budget.ToDate))
                .ForCtorParam(nameof(Budget.SpentAmount), options => options.MapFrom(source => source.SpentAmount))
                .ForCtorParam(nameof(Budget.RemainingAmount), options => options.MapFrom(source => source.BudgetAmount - source.SpentAmount))
                .ForCtorParam(nameof(Budget.TransactionCount), options => options.MapFrom(source => source.TransactionCount))
                .ForCtorParam(nameof(Budget.CreatedAtUtc), options => options.MapFrom(source => source.Budget.CreatedAtUtc))
                .ForCtorParam(nameof(Budget.TransactionCategoryId), options => options.MapFrom(source => source.Budget.TransactionCategoryId))
                .ForCtorParam(nameof(Budget.TransactionCategoryName), options => options.MapFrom(source => source.Budget.TransactionCategoryName))
                .ForCtorParam(nameof(Budget.Rules), options => options.MapFrom(source => source.Rules))
                .ForCtorParam(nameof(Budget.Components), options => options.MapFrom(source => source.Components));

            CreateMap<BudgetSalaryMappingSource, BudgetSalary>()
                .ForCtorParam(nameof(BudgetSalary.Id), options => options.MapFrom(source => source.Salary.Id))
                .ForCtorParam(nameof(BudgetSalary.Amount), options => options.MapFrom(source => source.Salary.Amount))
                .ForCtorParam(nameof(BudgetSalary.PayDay), options => options.MapFrom(source => source.Salary.PayDay))
                .ForCtorParam(nameof(BudgetSalary.FromMonth), options => options.MapFrom(source => source.Salary.FromMonth))
                .ForCtorParam(nameof(BudgetSalary.ToMonth), options => options.MapFrom(source => source.Salary.ToMonth))
                .ForCtorParam(nameof(BudgetSalary.IsCommitted), options => options.MapFrom(source => source.Salary.IsCommitted))
                .ForCtorParam(nameof(BudgetSalary.Month), options => options.MapFrom(source => source.Month))
                .ForCtorParam(nameof(BudgetSalary.PeriodStartDate), options => options.MapFrom(source => source.PeriodStartDate))
                .ForCtorParam(nameof(BudgetSalary.PeriodEndDate), options => options.MapFrom(source => source.PeriodEndDate))
                .ForCtorParam(nameof(BudgetSalary.AllocatedAmount), options => options.MapFrom(source => source.AllocatedAmount))
                .ForCtorParam(nameof(BudgetSalary.AvailableAmount), options => options.MapFrom(source => source.AvailableAmount))
                .ForCtorParam(nameof(BudgetSalary.BudgetCount), options => options.MapFrom(source => source.BudgetCount));

            CreateMap<BudgetComponentMappingSource, BudgetComponent>()
                .ForCtorParam(nameof(BudgetComponent.BudgetId), options => options.MapFrom(source => source.Budget.Id))
                .ForCtorParam(nameof(BudgetComponent.Name), options => options.MapFrom(source => source.Budget.Name))
                .ForCtorParam(nameof(BudgetComponent.Amount), options => options.MapFrom(source => source.Budget.Amount))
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

    internal sealed record BudgetMappingSource(
        BudgetEntity Budget,
        string Name,
        decimal BudgetAmount,
        bool IsComponent,
        int? ParentBudgetId,
        string? ParentBudgetName,
        decimal? ParentBudgetAmount,
        decimal? ParentBudgetSpentAmount,
        decimal? SalaryAllocatedAmount,
        decimal? SalaryAvailableAmount,
        decimal SpentAmount,
        int TransactionCount,
        IReadOnlyList<BudgetRule> Rules,
        IReadOnlyList<BudgetComponent> Components);

    internal sealed record BudgetSalaryMappingSource(
        BudgetSalaryEntity Salary,
        DateTime Month,
        DateTime PeriodStartDate,
        DateTime PeriodEndDate,
        decimal AllocatedAmount,
        decimal AvailableAmount,
        int BudgetCount);

    internal sealed record BudgetComponentMappingSource(
        BudgetEntity Budget,
        decimal SpentAmount,
        int TransactionCount,
        bool IsExcluded);
}
