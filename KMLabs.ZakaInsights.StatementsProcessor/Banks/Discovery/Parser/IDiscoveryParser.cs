using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Parser.Models;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Parser
{
    public interface IDiscoveryParser
    {
        Statement Parse(List<string> lines);
    }
}
