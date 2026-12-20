namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Represents the initial values proposed for a new budget period.
    /// </summary>
    /// <param name="BudgetMonth">The month represented by the budget period.</param>
    /// <param name="SalaryIncome">The suggested salary income, or zero when there is no positive amount to suggest.</param>
    public sealed record BudgetPeriodProposal(
        DateTime BudgetMonth,
        decimal SalaryIncome);
}
