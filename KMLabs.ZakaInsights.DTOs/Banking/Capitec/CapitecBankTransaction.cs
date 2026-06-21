namespace KMLabs.ZakaInsights.DTOs.Banking.Capitec
{
    public sealed record CapitecBankTransaction(
        string AccountNumber,
        DateTime Date,
        string Description,
        string Classification,
        decimal? MoneyIn,
        decimal? MoneyOut,
        decimal? Fee,
        decimal Balance);
}
