namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Csv
{
    internal sealed class DiscoveryCsvTransaction
    {
        public DateTime Date { get; init; }

        public string Type { get; init; } = string.Empty;

        public string Details { get; init; } = string.Empty;

        public decimal Amount { get; init; }

        public bool IsCredit { get; init; }
    }
}
