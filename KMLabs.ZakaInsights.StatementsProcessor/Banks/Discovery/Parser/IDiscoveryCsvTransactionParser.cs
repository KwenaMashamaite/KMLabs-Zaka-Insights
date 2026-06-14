using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Models.Csv;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Parser
{
    internal interface IDiscoveryCsvTransactionParser
    {
        Task<DiscoveryCsvTransactionExtract> ParseAsync(
            Stream stream,
            string fileName,
            CancellationToken ct = default);
    }
}
