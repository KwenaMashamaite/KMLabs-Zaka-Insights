using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Enums;

namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.Interfaces;

/// <summary>
/// Imports benefit documents through the matching category, provider and document-format importer.
/// </summary>
public interface IBenefitImportService
{
    /// <summary>
    /// Imports a benefit document using the requested provider implementation.
    /// </summary>
    /// <param name="benefitType">The category of benefit represented by the document.</param>
    /// <param name="provider">The provider that issued the document.</param>
    /// <param name="importType">The provider-specific document format.</param>
    /// <param name="stream">The benefit document content.</param>
    /// <param name="userId">The user receiving the benefit.</param>
    /// <param name="ct">A token used to cancel the import.</param>
    /// <returns>The identifier of the imported provider statement.</returns>
    Task<int> ImportAsync(
        BenefitType benefitType,
        BenefitProvider provider,
        Enum importType,
        Stream stream,
        string userId,
        CancellationToken ct = default);
}
