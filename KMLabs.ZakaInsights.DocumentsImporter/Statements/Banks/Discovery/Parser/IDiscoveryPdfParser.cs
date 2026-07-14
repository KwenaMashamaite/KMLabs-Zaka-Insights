using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Parser
{
    public interface IDiscoveryPdfParser
    {
        Statement Parse(List<string> lines);
    }
}
