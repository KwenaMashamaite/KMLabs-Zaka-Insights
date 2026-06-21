namespace KMLabs.ZakaInsights.DTOs.Banking.Discovery
{
    public sealed record DiscoveryBankTransaction(
        string AccountNumber,
        DateTime Date,
        string Type,
        string? CardNumberMasked,
        string Details,
        string ImportSource,
        decimal Amount,
        bool IsCredit);
}
