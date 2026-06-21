namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record ZInTransaction(
        string Provider,
        DateTime Date,
        string Description,
        string Category,
        decimal? MoneyIn,
        decimal? MoneyOut,
        decimal? Fee,
        decimal? Balance,
        string? CardReference,
        string? ImportSource);
}
