namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record Budget(
        int Id,
        string Name,
        decimal Amount,
        bool IsSystemGenerated,
        bool IsRecurring,
        bool IsComponent,
        int? ParentBudgetId,
        string? ParentBudgetName,
        decimal? ParentBudgetAmount,
        decimal? ParentBudgetSpentAmount,
        int? SalaryId,
        DateTime? SalaryMonth,
        decimal? SalaryAmount,
        decimal? SalaryAllocatedAmount,
        decimal? SalaryAvailableAmount,
        DateTime? FromDate,
        DateTime? ToDate,
        decimal SpentAmount,
        decimal RemainingAmount,
        int TransactionCount,
        DateTime CreatedAtUtc,
        int? TransactionCategoryId,
        string? TransactionCategoryName,
        IReadOnlyList<BudgetRule> Rules,
        IReadOnlyList<BudgetComponent> Components);
}
