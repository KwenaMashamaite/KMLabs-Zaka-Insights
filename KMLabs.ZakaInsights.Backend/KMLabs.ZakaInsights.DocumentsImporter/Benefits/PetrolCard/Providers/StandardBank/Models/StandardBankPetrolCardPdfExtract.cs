namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Models;

/// <summary>
/// Contains text lines and position-aware transaction rows read from a Standard Bank petrol-card PDF.
/// </summary>
internal sealed class StandardBankPetrolCardPdfExtract
{
    /// <summary>
    /// Gets the document text lines in visual order.
    /// </summary>
    public List<string> Lines { get; } = [];

    /// <summary>
    /// Gets the transaction-table rows extracted from the document.
    /// </summary>
    public List<StandardBankPetrolCardPdfTransactionRow> Transactions { get; } = [];
}
