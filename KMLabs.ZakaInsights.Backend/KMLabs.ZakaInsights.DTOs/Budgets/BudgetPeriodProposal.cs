namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Represents the initial values proposed for a new budget period.
    /// </summary>
    /// <param name="BudgetMonth">The month represented by the budget period.</param>
    /// <param name="SalaryIncome">The suggested salary income, or zero when there is no positive amount to suggest.</param>
    /// <param name="HasRecurringBudgetGap">Whether an earlier budget exists but the immediately preceding budget month is missing.</param>
    /// <param name="RecurringItems">Recurring items from the immediately preceding period, including their planned amounts and included parent relationships.</param>
    public sealed record BudgetPeriodProposal(
        DateTime BudgetMonth,
        decimal SalaryIncome,
        bool HasRecurringBudgetGap = false,
        IReadOnlyList<RecurringBudgetItemProposal>? RecurringItems = null);

    /// <summary>Represents a recurring item eligible for carry-over.</summary>
    public sealed record RecurringBudgetItemProposal(int Id, string Name, decimal Amount, int? ParentItemId);
}
