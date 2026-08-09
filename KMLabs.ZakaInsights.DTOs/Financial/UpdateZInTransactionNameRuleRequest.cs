namespace KMLabs.ZakaInsights.DTOs.Financial
{
    /// <summary>Contains revised values for a saved transaction name rule.</summary>
    /// <param name="Name">The revised customer-facing name.</param>
    /// <param name="ApplyToFutureTransactions">Whether future matching transactions should continue receiving the name.</param>
    public sealed record UpdateZInTransactionNameRuleRequest(
        string Name,
        bool ApplyToFutureTransactions);
}
