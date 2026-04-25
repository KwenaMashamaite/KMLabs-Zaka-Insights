namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery
{
    public interface IDiscoveryStatementImporter
    {
        Task ImportAsync(Stream stream, CancellationToken ct = default);
    }
}
