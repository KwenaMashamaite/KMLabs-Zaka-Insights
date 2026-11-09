using KMLabs.ZakaInsights.Domain.Settings;

namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>
    /// Represents the user's financial-data interpretation and reporting preferences.
    /// </summary>
    public sealed record FinancialSettings
    {
        /// <summary>
        /// Creates financial settings with the established application defaults.
        /// </summary>
        public FinancialSettings()
        {
        }

        /// <summary>
        /// Creates financial settings with the supplied preferences.
        /// </summary>
        /// <param name="internalTransferMatchingEnabled">Whether transfers between the user's accounts are matched.</param>
        /// <param name="crossBankTransferMatchingEnabled">Whether transfers between the user's banks are matched.</param>
        /// <param name="spendingAnalysisPeriod">The number of completed budget periods included in report comparisons.</param>
        /// <param name="reportContent">The sections included in generated budget reports.</param>
        /// <param name="savingsContributionPeriod">The number of preceding months included in savings contribution trends.</param>
        /// <param name="unprocessedTransactionsEnabled">Whether transactions without money-in, money-out or fee values are displayed.</param>
        /// <param name="interimBudgetReportsEnabled">Whether the user may generate non-persisted reports for an active budget.</param>
        public FinancialSettings(
            bool internalTransferMatchingEnabled,
            bool crossBankTransferMatchingEnabled,
            SpendingAnalysisPeriod spendingAnalysisPeriod = SpendingAnalysisPeriod.PreviousMonth,
            BudgetReportContentSettings? reportContent = null,
            SavingsContributionPeriod savingsContributionPeriod = SavingsContributionPeriod.PreviousMonth,
            bool unprocessedTransactionsEnabled = true,
            bool interimBudgetReportsEnabled = false)
        {
            InternalTransferMatchingEnabled = internalTransferMatchingEnabled;
            CrossBankTransferMatchingEnabled = crossBankTransferMatchingEnabled;
            SpendingAnalysisPeriod = spendingAnalysisPeriod;
            ReportContent = reportContent ?? new BudgetReportContentSettings();
            SavingsContributionPeriod = savingsContributionPeriod;
            UnprocessedTransactionsEnabled = unprocessedTransactionsEnabled;
            InterimBudgetReportsEnabled = interimBudgetReportsEnabled;
        }

        /// <summary>
        /// Gets a value indicating whether transfers between the user's accounts are matched.
        /// </summary>
        public bool InternalTransferMatchingEnabled { get; init; } = true;

        /// <summary>
        /// Gets a value indicating whether transfers between the user's banks are matched.
        /// </summary>
        public bool CrossBankTransferMatchingEnabled { get; init; } = true;

        /// <summary>
        /// Gets a value indicating whether transactions without money-in, money-out or fee values are displayed.
        /// </summary>
        public bool UnprocessedTransactionsEnabled { get; init; } = true;

        /// <summary>
        /// Gets the number of completed budget periods included in report comparisons.
        /// </summary>
        public SpendingAnalysisPeriod SpendingAnalysisPeriod { get; init; } = SpendingAnalysisPeriod.PreviousMonth;

        /// <summary>
        /// Gets the number of preceding months included in savings contribution trends.
        /// </summary>
        public SavingsContributionPeriod SavingsContributionPeriod { get; init; } = SavingsContributionPeriod.PreviousMonth;

        /// <summary>
        /// Gets the sections included in generated budget reports.
        /// </summary>
        public BudgetReportContentSettings ReportContent { get; init; } = new();

        /// <summary>
        /// Gets a value indicating whether non-persisted progress reports may be generated for an active budget.
        /// </summary>
        public bool InterimBudgetReportsEnabled { get; init; }
    }
}
