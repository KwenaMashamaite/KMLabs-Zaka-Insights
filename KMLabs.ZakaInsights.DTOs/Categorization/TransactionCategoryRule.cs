using KMLabs.ZakaInsights.DTOs.Rules;

namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    public sealed record TransactionCategoryRule(
        int Id,
        string Provider,
        string? Category,
        string? DescriptionValue,
        DescriptionMatchType? DescriptionMatchType,
        string? Name,
        bool IsExcluded = false);
}
