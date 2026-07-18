namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Provides replacement values for an existing budget.
    /// </summary>
    /// <param name="Amount">The total amount available to the budget.</param>
    /// <param name="PayDay">The day used to calculate the budget period.</param>
    /// <param name="FromMonth">The first month covered by the budget.</param>
    /// <param name="ToMonth">The last month covered by the budget.</param>
    public sealed record UpdateBudgetRequest(
        decimal Amount,
        int PayDay,
        DateTime FromMonth,
        DateTime ToMonth);
}
