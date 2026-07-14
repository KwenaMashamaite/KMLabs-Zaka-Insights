namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Csv
{
    internal sealed class DiscoveryCsvTransactionExtract
    {
        public string AccountNumber { get; init; } = string.Empty;

        public DateTime FromDate { get; init; }

        public DateTime ToDate { get; init; }

        public IReadOnlyList<DiscoveryCsvTransaction> Transactions { get; init; } = [];
    }
}
