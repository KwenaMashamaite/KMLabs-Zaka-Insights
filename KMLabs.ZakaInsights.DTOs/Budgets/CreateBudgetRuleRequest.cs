using KMLabs.ZakaInsights.DTOs.Rules;

namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record CreateBudgetRuleRequest(
        string? Provider,
        string? Category,
        string? DescriptionValue,
        DescriptionMatchType? DescriptionMatchType,
        string? Name);
}
