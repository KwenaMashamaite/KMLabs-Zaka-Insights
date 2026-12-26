using KMLabs.ZakaInsights.DTOs.Insights;

namespace KMLabs.ZakaInsights.Application.Models.Insights;

/// <summary>Intermediate activity analysis shared by the insight rules.</summary>
internal sealed record InsightAnalysis(
    InsightMovement? Current, InsightMovement? Previous,
    IReadOnlyList<InsightCategory> Categories, IReadOnlyList<InsightFinding> Findings);
