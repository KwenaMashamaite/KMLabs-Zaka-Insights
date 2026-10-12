namespace KMLabs.ZakaInsights.Application.Models.Loans
{
    /// <summary>
    /// Carries a calculated loan-category contribution into the response mapping.
    /// </summary>
    internal sealed record LoanCategoryBreakdownMappingSource(
        string Category,
        string DisplayName,
        decimal AmountOwed,
        decimal Percentage);
}
