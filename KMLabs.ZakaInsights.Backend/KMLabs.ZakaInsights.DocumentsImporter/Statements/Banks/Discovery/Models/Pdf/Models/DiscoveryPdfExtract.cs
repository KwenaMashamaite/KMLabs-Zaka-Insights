namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models
{
    /// <summary>Contains document text and transaction cells extracted from a Discovery statement.</summary>
    public sealed class DiscoveryPdfExtract
    {
        /// <summary>Gets the document text in page and line order for metadata recognition.</summary>
        public List<string> Lines { get; } = [];

        /// <summary>Gets transaction rows with provider categories separated from descriptions.</summary>
        public List<DiscoveryPdfTransactionRow> Transactions { get; } = [];
    }
}
