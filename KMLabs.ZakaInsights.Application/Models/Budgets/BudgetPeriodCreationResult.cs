namespace KMLabs.ZakaInsights.Application.Models.Budgets
{
    public sealed record BudgetPeriodCreationResult(
        IReadOnlyList<CreatedBudgetPeriod> CreatedPeriods,
        bool ActiveSalaryPeriodExists)
    {
        public bool CreatedAny => CreatedPeriods.Count > 0;
    }

    public sealed record CreatedBudgetPeriod(
        string UserId,
        DateTime SalaryMonth,
        DateTime FromDate,
        DateTime ToDate,
        int BudgetCount);
}
