namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record BudgetComponent(
        int BudgetItemId,
        string Name,
        decimal Amount,
        decimal SpentAmount,
        int TransactionCount,
        bool IsExcluded);
}
