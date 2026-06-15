using KMLabs.ZakaInsights.DTOs.Rules;

namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    public sealed record TransactionCategoryRule(
        int Id,
        string Provider,
        string? Category,
        string? DescriptionContains,
        DescriptionMatchType DescriptionMatchType = DescriptionMatchType.Contains);
}
