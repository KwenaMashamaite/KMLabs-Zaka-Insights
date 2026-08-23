namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record ZInProviderTransactionQuery(
        string Provider,
        ZInTransactionFilter Filter);
}
