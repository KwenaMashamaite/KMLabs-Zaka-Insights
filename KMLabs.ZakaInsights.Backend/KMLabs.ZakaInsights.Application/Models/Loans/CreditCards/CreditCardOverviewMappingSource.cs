using KMLabs.ZakaInsights.DTOs.Loans.CreditCards;

namespace KMLabs.ZakaInsights.Application.Models.Loans.CreditCards
{
    /// <summary>
    /// Carries calculated credit-card totals and mapped accounts into the response mapping.
    /// </summary>
    internal sealed record CreditCardOverviewMappingSource(
        decimal CombinedCreditLimit,
        decimal TotalOwed,
        decimal AvailableCredit,
        decimal OverallUtilizationPercent,
        IReadOnlyList<ZInCreditCard> CreditCards);
}
