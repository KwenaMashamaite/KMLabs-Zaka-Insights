namespace KMLabs.ZakaInsights.DTOs.Loans
{
    /// <summary>
    /// Summarizes the customer's debt across all implemented loan categories.
    /// </summary>
    /// <param name="TotalDebt">The total amount owed across included categories.</param>
    /// <param name="Categories">The category-level debt breakdown.</param>
    public sealed record ZInLoanOverview(
        decimal TotalDebt,
        IReadOnlyList<ZInLoanCategoryBreakdown> Categories);
}
