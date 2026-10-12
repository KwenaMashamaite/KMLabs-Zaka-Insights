namespace KMLabs.ZakaInsights.Application.Models.Loans.CreditCards
{
    /// <summary>
    /// Contains the monetary position calculated from one credit-card statement.
    /// </summary>
    internal sealed record CreditCardPosition(
        decimal CreditLimit,
        decimal AmountOwed,
        decimal AvailableCredit,
        decimal UtilizationPercent);
}
