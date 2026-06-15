using KMLabs.ZakaInsights.DTOs.Rules;

namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record BudgetRule(
        int Id,
        string? Provider,
        string? Category,
        string? DescriptionContains,
        DescriptionMatchType DescriptionMatchType = DescriptionMatchType.Contains);
}
