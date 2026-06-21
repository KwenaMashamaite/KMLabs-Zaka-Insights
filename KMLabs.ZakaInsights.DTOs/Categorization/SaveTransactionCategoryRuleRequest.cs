using KMLabs.ZakaInsights.DTOs.Rules;

namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    public sealed record SaveTransactionCategoryRuleRequest(
        string Provider,
        string? Category,
        string? DescriptionValue,
        DescriptionMatchType? DescriptionMatchType,
        string? Name);
}
