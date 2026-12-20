using BankCategoryIconEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.BankTransactionCategoryIcon;
using AutoMapper;
using KMLabs.ZakaInsights.DTOs.Categorization;
using KMLabs.ZakaInsights.DTOs.Rules;
using CategoryEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.TransactionCategory;
using ComponentEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.TransactionCategoryComponent;
using EntityDescriptionMatchType = KMLabs.ZakaInsights.DataAccess.Rules.DescriptionMatchType;
using RuleEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.TransactionCategoryRule;
using CustomCategoryEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.CustomTransactionCategory;

namespace KMLabs.ZakaInsights.Application.Mapping
{
    public sealed class CategorizationMappingProfile : Profile
    {
        public CategorizationMappingProfile()
        {
            CreateMap<BankCategoryIconEntity, BankTransactionCategoryIcon>();
            CreateMap<SaveBankTransactionCategoryIconRequest, BankTransactionCategoryIcon>();

            CreateMap<CustomCategoryEntity, CustomTransactionCategory>();

            CreateMap<CategoryEntity, TransactionCategory>()
                .ConvertUsing(MapCategory);

            CreateMap<RuleEntity, TransactionCategoryRule>()
                .ForCtorParam(nameof(TransactionCategoryRule.DescriptionMatchType), options => options.MapFrom(source => ToContractMatchType(source.DescriptionMatchType)))
                .ForCtorParam(nameof(TransactionCategoryRule.IsExcluded), options => options.MapFrom(_ => false));
        }

        private static TransactionCategory MapCategory(
            CategoryEntity category,
            TransactionCategory _,
            ResolutionContext context)
        {
            return new TransactionCategory(
                category.Id,
                category.Name,
                string.IsNullOrWhiteSpace(category.Icon) ? "category" : category.Icon,
                category.CreatedAtUtc,
                category.ParentCategoryId,
                category.ParentCategory?.Name,
                category.Rules
                    .OrderBy(rule => rule.Provider)
                    .ThenBy(rule => rule.Category)
                    .ThenBy(rule => rule.DescriptionValue)
                    .Select(context.Mapper.Map<TransactionCategoryRule>)
                    .ToList(),
                category.Components
                    .OrderBy(component => component.ChildCategory.Name)
                    .Select(MapChildComponent)
                    .ToList(),
                category.ParentComponents
                    .OrderBy(component => component.ParentCategory.Name)
                    .Select(MapParentComponent)
                    .ToList(),
                category.Subcategories
                    .OrderBy(subcategory => subcategory.Name)
                    .Select(MapSubcategory)
                    .ToList());
        }

        private static TransactionCategoryComponent MapChildComponent(ComponentEntity component)
        {
            return new TransactionCategoryComponent(
                component.ChildCategoryId,
                component.ChildCategory.Name,
                component.IsExcluded);
        }

        private static TransactionCategoryComponent MapParentComponent(ComponentEntity component)
        {
            return new TransactionCategoryComponent(
                component.ParentCategoryId,
                component.ParentCategory.Name,
                component.IsExcluded);
        }

        private static TransactionCategoryComponent MapSubcategory(CategoryEntity category)
        {
            return new TransactionCategoryComponent(
                category.Id,
                category.Name,
                false);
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
    }
}
