using KMLabs.ZakaInsights.DTOs.Rules;

namespace KMLabs.ZakaInsights.DTOs.Categorization
{
    public sealed record TransactionCategoryRuleOptions(
        string Provider,
        IReadOnlyList<string> TransactionTypes,
        IReadOnlyList<string> Descriptions,
        IReadOnlyList<TransactionDescriptionGroup> DescriptionsByTransactionType);
}
