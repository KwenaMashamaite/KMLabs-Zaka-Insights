namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record CreateBudgetRequest(
        string Name,
        decimal Amount,
        int SalaryId,
        DateTime SalaryMonth,
        DateTime? FromDate,
        DateTime? ToDate,
        bool IsRecurring,
        int? TransactionCategoryId,
        IReadOnlyList<CreateBudgetRuleRequest> Rules,
        IReadOnlyList<int> ComponentBudgetIds,
        IReadOnlyList<int> ExcludedComponentBudgetIds,
        string? Icon = null);
}
