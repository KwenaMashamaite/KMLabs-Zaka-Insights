namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record ZInMultiProviderTransactionQueryRequest(
        IReadOnlyList<ZInProviderTransactionQuery> Queries);
}
