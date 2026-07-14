namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Reader
{
    public interface IDiscoveryPdfReader
    {
        List<string> ReadLines(Stream stream);
    }
}
