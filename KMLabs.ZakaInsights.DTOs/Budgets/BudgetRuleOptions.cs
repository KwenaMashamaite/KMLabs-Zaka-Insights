namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record BudgetRuleOptions(
        string Provider,
        IReadOnlyList<string> Categories,
        IReadOnlyList<string> Descriptions);
}
