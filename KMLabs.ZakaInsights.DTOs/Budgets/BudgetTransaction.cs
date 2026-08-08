namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record BudgetTransaction(
        string Provider,
        DateTime Date,
        string Description,
        string Category,
        decimal Amount,
        string? AccountNumber = null,
        bool IsMoneyIn = false,
        string? Name = null);
}
