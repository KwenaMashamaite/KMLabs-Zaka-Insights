namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Resolver
{
    public interface IDiscoveryTransactionTypeResolver
    {
        Task<int> ResolveAsync(string type, CancellationToken ct = default);
    }
}
