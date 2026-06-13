namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record CreateBudgetSalaryRequest(
        decimal Amount,
        int PayDay,
        DateTime FromMonth,
        DateTime ToMonth,
        bool Confirmed);
}
