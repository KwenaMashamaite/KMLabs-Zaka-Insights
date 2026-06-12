namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record CreateBudgetRequest(
        string Name,
        decimal Amount,
        DateTime? FromDate,
        DateTime? ToDate,
        int? TransactionCategoryId,
        IReadOnlyList<CreateBudgetRuleRequest> Rules);
}
