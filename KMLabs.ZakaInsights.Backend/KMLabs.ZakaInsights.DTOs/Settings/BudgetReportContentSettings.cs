namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>
    /// Represents the sections that can be included in a generated budget report.
    /// </summary>
    public sealed record BudgetReportContentSettings
    {
        /// <summary>
        /// Creates report content settings with every available section enabled.
        /// </summary>
        public BudgetReportContentSettings()
        {
        }

        /// <summary>
        /// Creates report content settings with the supplied section selections.
        /// </summary>
        /// <param name="includeBudgets">Whether the required budget section is included.</param>
        /// <param name="includeIncomeBreakdown">Whether the income breakdown is included.</param>
        /// <param name="includeTransactionsBreakdown">Whether the transactions breakdown is included.</param>
        /// <param name="includeSavingsBreakdown">Whether the savings account health and progress sections are included.</param>
        public BudgetReportContentSettings(
            bool includeBudgets = true,
            bool includeIncomeBreakdown = true,
            bool includeTransactionsBreakdown = true,
            bool includeSavingsBreakdown = true)
        {
            IncludeBudgets = includeBudgets;
            IncludeIncomeBreakdown = includeIncomeBreakdown;
            IncludeTransactionsBreakdown = includeTransactionsBreakdown;
            IncludeSavingsBreakdown = includeSavingsBreakdown;
        }

        /// <summary>
        /// Gets a value indicating whether the required budget section is included.
        /// </summary>
        public bool IncludeBudgets { get; init; } = true;

        /// <summary>
        /// Gets a value indicating whether the income breakdown is included.
        /// </summary>
        public bool IncludeIncomeBreakdown { get; init; } = true;

        /// <summary>
        /// Gets a value indicating whether the transactions breakdown is included.
        /// </summary>
        public bool IncludeTransactionsBreakdown { get; init; } = true;

        /// <summary>
        /// Gets a value indicating whether the savings account health and progress sections are included.
        /// </summary>
        public bool IncludeSavingsBreakdown { get; init; } = true;
    }
}
