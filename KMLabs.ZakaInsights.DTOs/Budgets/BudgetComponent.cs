namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record BudgetComponent(
        int BudgetId,
        string Name,
        decimal Amount,
        decimal SpentAmount,
        int TransactionCount,
        bool IsExcluded);
}
