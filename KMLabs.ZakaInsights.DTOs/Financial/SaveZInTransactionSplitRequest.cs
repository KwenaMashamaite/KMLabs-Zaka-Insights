namespace KMLabs.ZakaInsights.DTOs.Financial
{
    /// <summary>Defines the child transactions that replace a parent transaction in calculations.</summary>
    /// <param name="Children">The independently managed child transactions.</param>
    public sealed record SaveZInTransactionSplitRequest(
        IReadOnlyList<SaveZInTransactionSplitChildRequest> Children);
}
