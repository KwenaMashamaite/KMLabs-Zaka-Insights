namespace KMLabs.ZakaInsights.DTOs.Banking.Capitec
{
    public sealed record CapitecBankTransaction(
        int Id,
        string AccountNumber,
        DateTime Date,
        string Description,
        string OriginalDescription,
        string? DescriptionOverride,
        string Classification,
        string OriginalClassification,
        string? ClassificationOverride,
        decimal? MoneyIn,
        decimal? MoneyOut,
        decimal? Fee,
        decimal Balance);
}
