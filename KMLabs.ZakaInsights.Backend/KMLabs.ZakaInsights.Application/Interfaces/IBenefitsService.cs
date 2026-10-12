using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DTOs.Benefits;

namespace KMLabs.ZakaInsights.Application.Interfaces;

/// <summary>
/// Provides import operations for employer-provided benefits.
/// </summary>
public interface IBenefitsService
{
    /// <summary>
    /// Gets the current user's petrol cards with their complete imported statement history.
    /// </summary>
    /// <param name="ct">A token used to cancel the query.</param>
    /// <returns>The petrol cards supplied by all currently supported providers.</returns>
    Task<IReadOnlyList<PetrolCardBenefit>> GetPetrolCardsAsync(CancellationToken ct = default);

    /// <summary>
    /// Updates the recurring monthly amount funded by the employer.
    /// </summary>
    /// <param name="provider">The provider that owns the petrol-card record.</param>
    /// <param name="petrolCardId">The petrol-card identifier.</param>
    /// <param name="companyLimit">The non-negative monthly company contribution.</param>
    /// <param name="ct">A token used to cancel the update.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task UpdatePetrolCardLimitAsync(
        string provider,
        int petrolCardId,
        decimal companyLimit,
        CancellationToken ct = default);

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
