namespace KMLabs.ZakaInsights.Application.Models.Loans
{
    /// <summary>
    /// Carries calculated cross-category debt totals into the response mapping.
    /// </summary>
    internal sealed record LoanOverviewMappingSource(
        decimal TotalDebt,
        IReadOnlyList<LoanCategoryBreakdownMappingSource> Categories);
}
