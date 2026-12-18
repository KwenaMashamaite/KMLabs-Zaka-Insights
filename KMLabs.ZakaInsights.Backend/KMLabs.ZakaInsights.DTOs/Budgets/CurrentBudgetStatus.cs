namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Describes the active budget and whether its spending needs attention.
    /// </summary>
    /// <param name="Budget">The active budget, or null when no period contains today.</param>
    /// <param name="OffTrack">Whether any top-level item exceeds its planned amount.</param>
    public sealed record CurrentBudgetStatus(Budget? Budget, bool OffTrack);
}
