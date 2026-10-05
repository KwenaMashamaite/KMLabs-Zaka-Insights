using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Parser;

/// <summary>
/// Parses Standard Bank petrol-card PDF extracts into strongly typed import data.
/// </summary>
internal interface IStandardBankPetrolCardPdfParser
{
    /// <summary>
    /// Parses and reconciles a Standard Bank petrol-card PDF extract.
    /// </summary>
    /// <param name="extract">The position-aware PDF extract.</param>
    /// <returns>The parsed petrol-card statement.</returns>
    StandardBankPetrolCardImport Parse(StandardBankPetrolCardPdfExtract extract);
}
