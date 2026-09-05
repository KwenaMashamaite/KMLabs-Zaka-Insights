using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Parser
{
    /// <summary>Converts extracted Discovery statement content into a typed statement.</summary>
    public interface IDiscoveryPdfParser
    {
        /// <summary>Parses metadata and transaction cells without restricting provider category names.</summary>
        /// <param name="extract">The statement text and spatially separated transaction cells.</param>
        /// <returns>The statement with the existing transaction category and description fields.</returns>
        Statement Parse(DiscoveryPdfExtract extract);
    }
}
