namespace KMLabs.ZakaInsights.DTOs.Financial
{
    /// <summary>Defines changes to an existing split child transaction.</summary>
    /// <param name="Description">The child transaction description.</param>
    /// <param name="Amount">The positive child amount.</param>
    /// <param name="Category">The provider category used by category and budget rules.</param>
    public sealed record UpdateZInSplitTransactionRequest(
        string Description,
        decimal Amount,
        string Category);
}
