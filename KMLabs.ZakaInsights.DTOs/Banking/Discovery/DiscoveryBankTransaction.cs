namespace KMLabs.ZakaInsights.DTOs.Banking.Discovery
{
    public sealed record DiscoveryBankTransaction(
        int Id,
        string AccountNumber,
        DateTime Date,
        string Type,
        string OriginalType,
        string? TypeOverride,
        string? CardNumberMasked,
        string Details,
        string OriginalDetails,
        string? DetailsOverride,
        string ImportSource,
        decimal Amount,
        bool IsCredit);
}
