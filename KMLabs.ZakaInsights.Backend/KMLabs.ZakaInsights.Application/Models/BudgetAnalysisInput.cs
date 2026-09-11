namespace KMLabs.ZakaInsights.Application.Models
{
    /// <summary>Contains pre-calculated facts supplied to the budget analysis agent.</summary>
    public sealed record BudgetAnalysisInput(
        string PeriodLabel,
        string Income,
        string TotalBudget,
        string TotalSpend,
        string Variance,
        string CashRemaining,
        string CashRetentionPercentage,
        IReadOnlyList<BudgetAnalysisPreviousPeriod> PreviousPeriods,
        IReadOnlyList<BudgetAnalysisCategory> Categories,
        IReadOnlyList<BudgetAnalysisDailySpend> HighestSpendDays,
        IReadOnlyList<BudgetAnalysisPeriodSegment> PeriodSegments,
        IReadOnlyList<BudgetAnalysisSpendingGroup> RepeatedSpendingGroups,
        IReadOnlyList<BudgetAnalysisSavingsGoal> SavingsGoals,
        bool SavingsDataAvailable,
        int TransactionCount);

    public sealed record BudgetAnalysisPreviousPeriod(
        string PeriodLabel,
        string TotalBudget,
        string TotalSpend,
        string Variance,
        string SpendChange,
        string SpendChangePercentage,
        string VarianceChange,
        string OverspendMovement);

    public sealed record BudgetAnalysisCategory(
        string Name,
        string Budget,
        string TargetType,
        string Status,
        string Actual,
        string Variance,
        string UsagePercentage,
        string ShareOfSpendPercentage,
        int TransactionCount,
        IReadOnlyList<BudgetAnalysisTransaction> LargestTransactions,
        IReadOnlyList<BudgetAnalysisSubcategory> Subcategories);

    public sealed record BudgetAnalysisTransaction(string Description, string Amount, string Date);
    public sealed record BudgetAnalysisDailySpend(string Date, string Amount, string ShareOfSpendPercentage);
    public sealed record BudgetAnalysisSubcategory(
        string Name,
        string Amount,
        string ShareOfCategoryPercentage,
        int TransactionCount);
    public sealed record BudgetAnalysisPeriodSegment(
        string Label,
        string Amount,
        string ShareOfSpendPercentage,
        int TransactionCount);
    public sealed record BudgetAnalysisSpendingGroup(
        string Description,
        string Category,
        string Amount,
        string ShareOfSpendPercentage,
        int TransactionCount,
        string AverageAmount,
        string LargestAmount);
}
