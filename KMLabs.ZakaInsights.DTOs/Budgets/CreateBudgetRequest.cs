namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Provides the values required to create a budget for a financial period.
    /// </summary>
    /// <param name="Amount">The total amount available to the budget.</param>
    /// <param name="PayDay">The day used to calculate the budget period.</param>
    /// <param name="FromMonth">The first month covered by the budget.</param>
    /// <param name="ToMonth">The last month covered by the budget.</param>
    /// <param name="Confirmed">Whether the user confirmed the proposed budget.</param>
    public sealed record CreateBudgetRequest(
        decimal Amount,
        int PayDay,
        DateTime FromMonth,
        DateTime ToMonth,
        bool Confirmed);
}
