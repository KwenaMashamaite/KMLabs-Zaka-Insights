namespace KMLabs.ZakaInsights.Web.Features.Insights.Services
{
    public interface IInsightsFilterState
    {
        InsightsFilterSnapshot? Snapshot { get; set; }
    }
}
