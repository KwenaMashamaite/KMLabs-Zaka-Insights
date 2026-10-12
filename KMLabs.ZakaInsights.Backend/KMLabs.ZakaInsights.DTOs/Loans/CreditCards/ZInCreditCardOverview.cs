namespace KMLabs.ZakaInsights.DTOs.Loans.CreditCards
{
    /// <summary>
    /// Summarizes the latest computed credit-card positions for the current user.
    /// </summary>
    /// <param name="CombinedCreditLimit">The sum of the latest account credit limits.</param>
    /// <param name="TotalOwed">The sum owed across the latest account positions.</param>
    /// <param name="AvailableCredit">The combined remaining credit.</param>
    /// <param name="OverallUtilizationPercent">The percentage of the combined limit currently used.</param>
    /// <param name="CreditCards">The provider account positions included in the summary.</param>
    public sealed record ZInCreditCardOverview(
        decimal CombinedCreditLimit,
        decimal TotalOwed,
        decimal AvailableCredit,
        decimal OverallUtilizationPercent,
        IReadOnlyList<ZInCreditCard> CreditCards);
}
