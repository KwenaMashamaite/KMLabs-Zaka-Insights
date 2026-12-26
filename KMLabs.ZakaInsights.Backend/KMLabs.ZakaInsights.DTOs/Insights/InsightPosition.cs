using KMLabs.ZakaInsights.DTOs.Loans;

namespace KMLabs.ZakaInsights.DTOs.Insights;

/// <summary>Latest reported balances, independent of activity filters. Null indicates unavailable data.</summary>
public sealed record InsightPosition(
    DateTime? DataThrough, decimal? Cash, decimal? Savings, decimal? Debt, decimal? Net,
    decimal? CreditLimit, decimal? AvailableCredit, decimal? Utilization, IReadOnlyList<ZInLoanCategoryBreakdown> DebtCategories,
    bool Complete);
