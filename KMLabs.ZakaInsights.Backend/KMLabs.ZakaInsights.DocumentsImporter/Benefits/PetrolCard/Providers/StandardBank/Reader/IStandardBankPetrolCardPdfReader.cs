using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Reader;

/// <summary>
/// Reads text and transaction cells from Standard Bank petrol-card PDFs.
/// </summary>
internal interface IStandardBankPetrolCardPdfReader
{
    /// <summary>
    /// Reads the supplied Standard Bank petrol-card PDF.
    /// </summary>
    /// <param name="stream">The PDF content.</param>
    /// <returns>The position-aware PDF extract.</returns>
    StandardBankPetrolCardPdfExtract Read(Stream stream);
}
