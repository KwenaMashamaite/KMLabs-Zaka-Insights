using KMLabs.ZakaInsights.Application.Models;

namespace KMLabs.ZakaInsights.Application.Interfaces;

/// <summary>
/// Provides import operations for employer-provided benefits.
/// </summary>
public interface IBenefitsService
{
    /// <summary>
    /// Imports a benefit document for the current user.
    /// </summary>
    /// <param name="content">The benefit document content.</param>
    /// <param name="benefit">The benefit category selected by the user.</param>
    /// <param name="provider">The provider that issued the document.</param>
    /// <param name="ct">A token used to cancel the import.</param>
    /// <returns>The identifier of the imported or replaced provider statement.</returns>
    Task<BenefitImportResult> ImportAsync(
        Stream content,
        string benefit,
        string provider,
        CancellationToken ct = default);

    /// <summary>
    /// Associates a retained source document with an imported benefit statement.
    /// </summary>
    /// <param name="benefit">The imported benefit category.</param>
    /// <param name="provider">The provider that issued the statement.</param>
    /// <param name="statementId">The imported provider statement identifier.</param>
    /// <param name="documentId">The retained source document identifier.</param>
    /// <param name="ct">A token used to cancel the update.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task LinkDocumentAsync(
        string benefit,
        string provider,
        int statementId,
        int documentId,
        CancellationToken ct = default);
}
