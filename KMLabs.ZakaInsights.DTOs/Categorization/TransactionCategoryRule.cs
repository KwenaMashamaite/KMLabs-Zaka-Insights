namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    public sealed record TransactionCategoryRule(
        int Id,
        string Provider,
        TransactionCategoryRuleMatchType MatchType,
        string MatchValue);
}
