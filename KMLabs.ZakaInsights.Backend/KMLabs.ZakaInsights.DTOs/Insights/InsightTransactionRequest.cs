namespace KMLabs.ZakaInsights.DTOs.Insights;

/// <summary>Identifies the supporting reportable transactions and a bounded page.</summary>
public sealed record InsightTransactionRequest(
    InsightRequest Scope, string? Flow, string? Category, string? Merchant, int Offset = 0);
