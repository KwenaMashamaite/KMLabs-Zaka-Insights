namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record UpdateBudgetRequest(
        string Name,
        decimal Amount,
        DateTime? FromDate,
        DateTime? ToDate,
        int? TransactionCategoryId,
        IReadOnlyList<CreateBudgetRuleRequest> Rules);
}
