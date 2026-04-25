using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Models.Pdf.Models;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Parser
{
    public interface IDiscoveryPdfParser
    {
        Statement Parse(List<string> lines);
    }
}
