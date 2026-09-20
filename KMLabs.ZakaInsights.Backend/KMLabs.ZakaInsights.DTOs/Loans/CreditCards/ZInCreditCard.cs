namespace KMLabs.ZakaInsights.DTOs.Loans.CreditCards
{
    /// <summary>
    /// Represents the latest computed position for one credit-card account.
    /// </summary>
    /// <param name="Provider">The normalized financial-provider key.</param>
    /// <param name="ProviderName">The customer-facing provider name.</param>
    /// <param name="AccountName">The customer-facing account name.</param>
    /// <param name="MaskedAccountNumber">The masked provider account number.</param>
    /// <param name="CreditLimit">The statement credit limit.</param>
    /// <param name="AmountOwed">The amount owed at the end of the statement period.</param>
    /// <param name="AvailableCredit">The remaining credit at the end of the statement period.</param>
    /// <param name="UtilizationPercent">The percentage of the limit that was used.</param>
    /// <param name="DataThrough">The final date covered by the source statement.</param>
    public sealed record ZInCreditCard(
        string Provider,
        string ProviderName,
        string AccountName,
        string MaskedAccountNumber,
        decimal CreditLimit,
        decimal AmountOwed,
        decimal AvailableCredit,
        decimal UtilizationPercent,
        DateTime DataThrough);
}
