namespace KMLabs.ZakaInsights.Application.Models
{
    public sealed record CapitecBankTransaction(
        DateTime Date,
        string Description,
        string Classification,
        decimal? MoneyIn,
        decimal? MoneyOut,
        decimal? Fee,
        decimal Balance);
}
