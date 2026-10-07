namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>
    /// Represents the sections that can be included in a generated budget report.
    /// </summary>
    public sealed record BudgetReportContentSettings
    {
        /// <summary>
        /// Creates report content settings with the established application defaults.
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
        /// <param name="includeAiInsights">Whether AI-generated insights, interpretations and recommendations are included.</param>
        /// <param name="includeBenefits">Whether employer-funded benefits are included.</param>
        public BudgetReportContentSettings(
            bool includeBudgets = true,
            bool includeIncomeBreakdown = true,
            bool includeTransactionsBreakdown = true,
            bool includeSavingsBreakdown = true,
            bool includeAiInsights = false,
            bool includeBenefits = true)
        {
            IncludeBudgets = includeBudgets;
            IncludeIncomeBreakdown = includeIncomeBreakdown;
            IncludeTransactionsBreakdown = includeTransactionsBreakdown;
            IncludeSavingsBreakdown = includeSavingsBreakdown;
            IncludeAiInsights = includeAiInsights;
            IncludeBenefits = includeBenefits;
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

        /// <summary>
        /// Gets a value indicating whether AI-generated insights, interpretations and recommendations are included.
        /// </summary>
        public bool IncludeAiInsights { get; init; }

        /// <summary>
        /// Gets a value indicating whether employer-funded benefits are included.
        /// </summary>
        public bool IncludeBenefits { get; init; } = true;
    }
}
