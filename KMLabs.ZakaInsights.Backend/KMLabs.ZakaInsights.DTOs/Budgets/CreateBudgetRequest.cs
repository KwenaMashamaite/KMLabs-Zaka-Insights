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
    /// <param name="RecurringItems">The chosen recurring items and their amounts, or null to carry over all eligible items.</param>
    public sealed record CreateBudgetRequest(
        decimal Amount,
        int PayDay,
        DateTime FromMonth,
        DateTime ToMonth,
        bool Confirmed,
        IReadOnlyList<RecurringBudgetItemSelection>? RecurringItems = null);

    /// <summary>Identifies an eligible recurring item and its planned amount for the new period.</summary>
    public sealed record RecurringBudgetItemSelection(int Id, decimal Amount);
}
