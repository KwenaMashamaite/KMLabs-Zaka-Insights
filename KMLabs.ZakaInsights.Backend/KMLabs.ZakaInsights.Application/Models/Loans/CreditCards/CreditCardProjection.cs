namespace KMLabs.ZakaInsights.Application.Models.Loans.CreditCards
{
    /// <summary>
    /// Represents a fully calculated credit-card projection ready for persistence.
    /// </summary>
    internal sealed record CreditCardProjection(
        string UserId,
        string Provider,
        string AccountNumber,
        string AccountName,
        decimal CreditLimit,
        decimal AmountOwed,
        decimal AvailableCredit,
        decimal UtilizationPercent,
        DateTime DataThrough,
        DateTime UpdatedAtUtc);
}
