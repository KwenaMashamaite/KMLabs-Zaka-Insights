namespace KMLabs.ZakaInsights.DTOs.Banking.Discovery
{
    public sealed record DiscoveryBankTransaction(
        DateTime Date,
        string Type,
        string? CardNumberMasked,
        string Details,
        string ImportSource,
        decimal Amount,
        bool IsCredit);
}
