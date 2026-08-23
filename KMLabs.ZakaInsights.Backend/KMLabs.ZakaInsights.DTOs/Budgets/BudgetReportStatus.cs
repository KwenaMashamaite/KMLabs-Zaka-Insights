namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Describes the spending health of a reportable budget.
    /// </summary>
    public enum BudgetReportStatus
    {
        /// <summary>The budget exceeded its target.</summary>
        Overspending,

        /// <summary>The budget is within its expected range.</summary>
        DoingOkay,

        /// <summary>The budget did not reach its minimum target.</summary>
        TargetNotMet,

        /// <summary>The budget has substantial allocation remaining.</summary>
        Underspending
    }
}
