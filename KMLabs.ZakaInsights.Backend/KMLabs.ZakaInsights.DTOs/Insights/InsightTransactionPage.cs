using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.DTOs.Insights;

/// <summary>A page of the exact underlying transactions contributing to an insight.</summary>
public sealed record InsightTransactionPage(IReadOnlyList<ZInTransaction> Transactions, int Total, int Offset);
