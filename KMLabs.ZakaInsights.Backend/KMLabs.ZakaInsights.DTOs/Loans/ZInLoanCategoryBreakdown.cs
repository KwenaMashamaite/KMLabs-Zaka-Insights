namespace KMLabs.ZakaInsights.DTOs.Loans
{
    /// <summary>
    /// Represents one loan category's contribution to the customer's total debt.
    /// </summary>
    /// <param name="Category">The stable category key.</param>
    /// <param name="DisplayName">The customer-facing category name.</param>
    /// <param name="AmountOwed">The total amount currently owed in the category.</param>
    /// <param name="Percentage">The category's percentage of total debt.</param>
    public sealed record ZInLoanCategoryBreakdown(
        string Category,
        string DisplayName,
        decimal AmountOwed,
        decimal Percentage);
}
