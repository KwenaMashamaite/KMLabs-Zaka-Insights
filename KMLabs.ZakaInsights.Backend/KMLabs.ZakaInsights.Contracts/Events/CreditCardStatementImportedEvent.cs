namespace KMLabs.ZakaInsights.Contracts.Events
{
    /// <summary>
    /// Describes the raw credit facts made available after a credit-card statement is imported.
    /// </summary>
    /// <param name="UserId">The identifier of the account owner.</param>
    /// <param name="Provider">The normalized financial-provider key.</param>
    /// <param name="AccountNumber">The provider account number.</param>
    /// <param name="AccountName">The customer-facing account name.</param>
    /// <param name="StatementPeriodEnd">The final date covered by the statement.</param>
    /// <param name="ClosingBalance">The provider-reported closing balance.</param>
    /// <param name="CreditLimit">The provider-reported credit limit, when supplied directly.</param>
    /// <param name="AvailableBalance">The provider-reported available balance, when supplied directly.</param>
    public sealed record CreditCardStatementImportedEvent(
        string UserId,
        string Provider,
        string AccountNumber,
        string AccountName,
        DateTime StatementPeriodEnd,
        decimal ClosingBalance,
        decimal? CreditLimit,
        decimal? AvailableBalance) : IIntegrationEvent;
}
