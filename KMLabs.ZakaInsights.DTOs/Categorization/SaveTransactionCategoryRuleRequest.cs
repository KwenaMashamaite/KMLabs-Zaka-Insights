namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    public sealed record SaveTransactionCategoryRuleRequest(
        string Provider,
        TransactionCategoryRuleMatchType MatchType,
        string MatchValue);
}
