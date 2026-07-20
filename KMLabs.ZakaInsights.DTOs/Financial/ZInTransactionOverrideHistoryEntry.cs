namespace KMLabs.ZakaInsights.DTOs.Financial
{
    /// <summary>Represents one immutable transaction override change.</summary>
    /// <param name="Id">The history entry identifier.</param>
    /// <param name="Field">The transaction field that changed.</param>
    /// <param name="PreviousValue">The previous override, or <see langword="null"/> for the imported value.</param>
    /// <param name="NewValue">The new override, or <see langword="null"/> when reverted.</param>
    /// <param name="ChangedAtUtc">When the change occurred.</param>
    public sealed record ZInTransactionOverrideHistoryEntry(
        long Id,
        string Field,
        string? PreviousValue,
        string? NewValue,
        DateTime ChangedAtUtc);
}
