namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models
{
    /// <summary>Contains the unformatted cells of one Discovery PDF transaction row.</summary>
    /// <param name="Date">The transaction date text.</param>
    /// <param name="CardNumberMasked">The optional masked card number.</param>
    /// <param name="Type">The complete provider category from the Type column, including wrapped text.</param>
    /// <param name="Details">The complete description from the Details column.</param>
    /// <param name="Amount">The signed transaction amount, excluding any balance column.</param>
    public sealed record DiscoveryPdfTransactionRow(
        string Date,
        string? CardNumberMasked,
        string Type,
        string Details,
        string Amount);
}
