namespace KMLabs.ZakaInsights.Application.Models
{
    public sealed record DiscoveryBankTransaction(
        DateTime Date,
        string Type,
        string? CardNumberMasked,
        string Details,
        decimal Amount,
        bool IsCredit);
}
