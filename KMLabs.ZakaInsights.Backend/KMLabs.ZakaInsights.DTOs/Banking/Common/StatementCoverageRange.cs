namespace KMLabs.ZakaInsights.DTOs.Banking.Common;

/// <summary>Actual inclusive source statement dates used to establish reporting coverage.</summary>
public sealed record StatementCoverageRange(DateTime From, DateTime To, decimal? ClosingBalance = null, decimal? AvailableCredit = null);
