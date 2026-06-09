namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record UpdateBudgetRequest(
        string Name,
        decimal Amount,
        DateTime? FromDate,
        DateTime? ToDate,
        IReadOnlyList<CreateBudgetRuleRequest> Rules);
}
