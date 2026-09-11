namespace KMLabs.ZakaInsights.Application.Models
{
    /// <summary>Contains report-period progress for a savings goal available to the budget adviser.</summary>
    public sealed record BudgetAnalysisSavingsGoal(
        string Name,
        string Target,
        string Saved,
        string Shortfall,
        string ProgressPercentage);
}
