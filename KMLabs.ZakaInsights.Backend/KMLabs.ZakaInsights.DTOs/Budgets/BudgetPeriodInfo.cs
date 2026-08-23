namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Identifies one available budget period without loading its allocation details.
    /// </summary>
    /// <param name="Id">The owning budget identifier.</param>
    /// <param name="Month">The month represented by the period.</param>
    /// <param name="PeriodStartDate">The first date included in the period.</param>
    /// <param name="PeriodEndDate">The final date included in the period.</param>
    public sealed record BudgetPeriodInfo(
        int Id,
        DateTime Month,
        DateTime PeriodStartDate,
        DateTime PeriodEndDate);
}
