namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    public sealed record BudgetSalary(
        int Id,
        decimal Amount,
        int PayDay,
        DateTime FromMonth,
        DateTime ToMonth,
        bool IsCommitted,
        DateTime Month,
        DateTime PeriodStartDate,
        DateTime PeriodEndDate,
        decimal AllocatedAmount,
        decimal AvailableAmount,
        int BudgetCount);
}
