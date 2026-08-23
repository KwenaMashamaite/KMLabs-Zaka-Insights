using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Csv;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Parser
{
    internal interface IDiscoveryCsvTransactionParser
    {
        Task<DiscoveryCsvTransactionExtract> ParseAsync(
            Stream stream,
            string fileName,
            CancellationToken ct = default);
    }
}
