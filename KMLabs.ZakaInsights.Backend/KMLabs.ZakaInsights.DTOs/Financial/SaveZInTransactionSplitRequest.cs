namespace KMLabs.ZakaInsights.DTOs.Financial
{
    /// <summary>Defines the child transactions that replace a parent transaction in calculations.</summary>
    /// <param name="Children">The independently managed child transactions.</param>
    /// <param name="ExpectUnsplit">True when creating a new split that must not replace saved lines.</param>
    public sealed record SaveZInTransactionSplitRequest(
        IReadOnlyList<SaveZInTransactionSplitChildRequest> Children,
        bool ExpectUnsplit = false);
}
