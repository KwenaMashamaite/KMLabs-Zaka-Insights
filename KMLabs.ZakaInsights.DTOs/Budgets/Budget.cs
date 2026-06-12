namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record Budget(
        int Id,
        string Name,
        decimal Amount,
        DateTime? FromDate,
        DateTime? ToDate,
        decimal SpentAmount,
        decimal RemainingAmount,
        int TransactionCount,
        DateTime CreatedAtUtc,
        int? TransactionCategoryId,
        string? TransactionCategoryName,
        IReadOnlyList<BudgetRule> Rules);
}
