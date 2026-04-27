namespace KMLabs.ZakaInsights.DTOs.Banking.Discovery
{
    public sealed record DiscoveryBankTransaction(
        DateTime Date,
        string Type,
        string? CardNumberMasked,
        string Details,
        decimal Amount,
        bool IsCredit);
}
