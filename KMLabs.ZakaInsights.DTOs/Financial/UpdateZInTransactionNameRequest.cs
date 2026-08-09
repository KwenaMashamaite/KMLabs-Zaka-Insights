namespace KMLabs.ZakaInsights.DTOs.Financial
{
    /// <summary>Contains the name assigned to a transaction and its application scope.</summary>
    /// <param name="Name">The customer-facing name to assign.</param>
    /// <param name="ApplyToMatchingTransactions">Whether existing transactions with the same imported description should receive the name.</param>
    /// <param name="ApplyToFutureTransactions">Whether future transactions with the same imported description should receive the name.</param>
    public sealed record UpdateZInTransactionNameRequest(
        string Name,
        bool ApplyToMatchingTransactions = false,
        bool ApplyToFutureTransactions = false);
}
