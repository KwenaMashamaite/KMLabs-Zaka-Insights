namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Reader
{
    public interface IDiscoveryPdfReader
    {
        List<string> ReadLines(Stream stream);
    }
}
