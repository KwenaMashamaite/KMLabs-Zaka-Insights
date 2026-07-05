namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record ZInTransaction(
        string Provider,
        int Id,
        string AccountNumber,
        DateTime Date,
        string Description,
        string OriginalDescription,
        string? DescriptionOverride,
        string Category,
        string OriginalCategory,
        string? CategoryOverride,
        decimal? MoneyIn,
        decimal? MoneyOut,
        decimal? Fee,
        decimal? Balance,
        string? CardReference,
        string? ImportSource)
    {
        public bool IsMatchedInternalTransfer { get; init; }
    }
}
