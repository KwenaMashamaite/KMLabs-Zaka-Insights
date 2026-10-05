using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Enums;

namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.Interfaces;

/// <summary>
/// Imports one benefit document format for a specific provider.
/// </summary>
internal interface IBenefitImporter
{
    /// <summary>
    /// Gets the supported benefit category.
    /// </summary>
    BenefitType BenefitType { get; }

    /// <summary>
    /// Gets the supported benefit provider.
    /// </summary>
    BenefitProvider Provider { get; }

    /// <summary>
    /// Gets the provider-specific import type.
    /// </summary>
    Enum ImportType { get; }

    /// <summary>
    /// Imports the supplied benefit document.
    /// </summary>
    /// <param name="stream">The benefit document content.</param>
    /// <param name="userId">The user receiving the benefit.</param>
    /// <param name="ct">A token used to cancel the import.</param>
    /// <returns>The identifier of the imported provider statement.</returns>
    Task<int> ImportAsync(
        Stream stream,
        string userId,
        CancellationToken ct = default);
}
