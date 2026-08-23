namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record ZInCombinedCreditUtilizationRequest(
        IReadOnlyList<ZInCreditAccountReference> Accounts);
}
