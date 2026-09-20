namespace KMLabs.ZakaInsights.Contracts.Events
{
    /// <summary>
    /// Describes credit-card transaction activity made available after a transaction export is imported.
    /// </summary>
    /// <param name="UserId">The identifier of the account owner.</param>
    /// <param name="Provider">The normalized financial-provider key.</param>
    /// <param name="AccountNumber">The provider account number.</param>
    /// <param name="DataThrough">The final date covered by the transaction export.</param>
    /// <param name="DebitAmount">The total newly imported debit activity.</param>
    /// <param name="CreditAmount">The total newly imported credit activity.</param>
    public sealed record CreditCardTransactionsImportedEvent(
        string UserId,
        string Provider,
        string AccountNumber,
        DateTime DataThrough,
        decimal DebitAmount,
        decimal CreditAmount) : IIntegrationEvent;
}
