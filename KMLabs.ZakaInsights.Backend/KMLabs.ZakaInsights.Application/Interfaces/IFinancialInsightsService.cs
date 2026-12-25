using KMLabs.ZakaInsights.DTOs.Insights;

namespace KMLabs.ZakaInsights.Application.Interfaces;

/// <summary>Analyses the authenticated user's financial records without an external analysis service.</summary>
public interface IFinancialInsightsService
{
    /// <summary>Returns scoped activity, evidence-based insights and the latest financial position.</summary>
    Task<InsightSnapshot> GetAsync(InsightRequest request, CancellationToken ct = default);

    /// <summary>Returns the reportable records underlying the specified finding.</summary>
    Task<InsightTransactionPage> GetTransactionsAsync(InsightTransactionRequest request, CancellationToken ct = default);
}
