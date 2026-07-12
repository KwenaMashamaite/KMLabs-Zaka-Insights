namespace KMLabs.ZakaInsights.Application.Models
{
    /// <summary>Contains strongly typed narrative content for an Advanced budget report.</summary>
    public sealed record BudgetAnalysisInsight(
        IReadOnlyList<BudgetAnalysisNarrative> ExecutiveSummary,
        IReadOnlyList<BudgetAnalysisNarrative> KeyInsights,
        IReadOnlyList<BudgetAnalysisNarrative> SpendingHighlights,
        string PerformanceInterpretation,
        string ComparisonSummary,
        string DailyPatternInterpretation,
        IReadOnlyList<BudgetAnalysisNarrative> Recommendations,
        string NextPeriodFocus);

    public sealed record BudgetAnalysisNarrative(string Title, string Content, string Tone = "Neutral");
}
