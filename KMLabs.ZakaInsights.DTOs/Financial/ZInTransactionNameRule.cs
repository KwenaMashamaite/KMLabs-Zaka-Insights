namespace KMLabs.ZakaInsights.DTOs.Financial
{
    /// <summary>Represents a customer-defined name applied to one or more transactions.</summary>
    /// <param name="Provider">The financial provider key.</param>
    /// <param name="Id">The provider name-rule identifier.</param>
    /// <param name="TransactionId">The single transaction identifier when the rule is transaction-scoped.</param>
    /// <param name="Name">The customer-facing transaction name.</param>
    /// <param name="Description">The original imported description used by the rule.</param>
    /// <param name="ApplyToFutureTransactions">Whether future matching transactions receive the name.</param>
    /// <param name="CreatedAtUtc">When the name rule was created.</param>
    public sealed record ZInTransactionNameRule(
        string Provider,
        int Id,
        int? TransactionId,
        string Name,
        string Description,
        bool ApplyToFutureTransactions,
        DateTime CreatedAtUtc);
}
