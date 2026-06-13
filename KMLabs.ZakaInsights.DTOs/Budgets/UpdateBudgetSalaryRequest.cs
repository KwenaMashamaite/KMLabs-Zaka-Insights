namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record UpdateBudgetSalaryRequest(
        decimal Amount,
        int PayDay,
        DateTime FromMonth,
        DateTime ToMonth);
}
