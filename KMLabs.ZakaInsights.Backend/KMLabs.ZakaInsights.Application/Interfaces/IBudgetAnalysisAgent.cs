using KMLabs.ZakaInsights.Application.Models;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>Produces constrained narrative insight for Advanced budget reports.</summary>
    public interface IBudgetAnalysisAgent
    {
        /// <summary>Interprets already-calculated budget facts without recalculating them.</summary>
        Task<BudgetAnalysisInsight> AnalyzeAsync(
            BudgetAnalysisInput input,
            CancellationToken ct = default);
    }
}
