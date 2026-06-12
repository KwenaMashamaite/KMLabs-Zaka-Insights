namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    public sealed record SaveTransactionCategoryRuleRequest(
        string Provider,
        string? Category,
        string? DescriptionContains);
}
