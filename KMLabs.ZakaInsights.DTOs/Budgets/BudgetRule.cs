namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record BudgetRule(
        int Id,
        string? Provider,
        string? Category,
        string? DescriptionContains);
}
