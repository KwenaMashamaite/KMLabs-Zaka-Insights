namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Identifies a selectable budget period without calculating its allocation.
    /// </summary>
    /// <param name="Id">The budget identifier, shared by the months covered by the budget.</param>
    /// <param name="Month">The month represented by this option.</param>
    /// <param name="PeriodStartDate">The first date of the period.</param>
    /// <param name="PeriodEndDate">The last date of the period.</param>
    /// <param name="IsFinalized">Whether the budget is read-only.</param>
    /// <param name="FromMonth">The first month covered by the budget.</param>
    /// <param name="ToMonth">The final month covered by the budget.</param>
    public sealed record BudgetPeriodOption(
        int Id,
        DateTime Month,
        DateTime PeriodStartDate,
        DateTime PeriodEndDate,
        bool IsFinalized,
        DateTime FromMonth,
        DateTime ToMonth);
}
