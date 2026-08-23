namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Represents the initial values proposed for a new budget period.
    /// </summary>
    /// <param name="BudgetMonth">The month represented by the budget period.</param>
    /// <param name="SalaryIncome">The salary income available for the budget period.</param>
    public sealed record BudgetPeriodProposal(
        DateTime BudgetMonth,
        decimal SalaryIncome);
}
