namespace KMLabs.ZakaInsights.DTOs.Financial
{
    /// <summary>Defines the editable values for one child in a transaction split.</summary>
    /// <param name="Description">The child transaction description.</param>
    /// <param name="Amount">The positive child amount.</param>
    /// <param name="Category">The provider category used by category and budget rules.</param>
    public sealed record SaveZInTransactionSplitChildRequest(
        string Description,
        decimal Amount,
        string Category);
}
