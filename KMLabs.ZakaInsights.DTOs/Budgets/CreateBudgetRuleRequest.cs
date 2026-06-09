namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record CreateBudgetRuleRequest(
        string? Provider,
        string? Category,
        string? DescriptionContains);
}
