using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Enums;
using KMLabs.ZakaInsights.DTOs.Benefits;

namespace KMLabs.ZakaInsights.Application.Providers;

/// <summary>
/// Defines provider-owned petrol-card persistence and projection operations.
/// </summary>
public interface IPetrolCardProviderAdapter
{
    /// <summary>Runs a server-owned final validation and mutation against the same scoped store.</summary>
    /// <typeparam name="T">The type of the write outcome.</typeparam>
    /// <param name="write">The operation to validate and apply.</param>
    /// <param name="isApplied">Determines whether the outcome should commit.</param>
    /// <param name="ct">Cancels the operation.</param>
    /// <returns>The operation outcome.</returns>
    Task<T> InWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct);

    /// <summary>
    /// Gets the provider represented by this adapter.
    /// </summary>
    BenefitProvider Provider { get; }

    /// <summary>
    /// Gets the import type accepted by this provider.
    /// </summary>
    Enum ImportType { get; }

    /// <summary>
    /// Gets the current user's petrol cards from the provider-owned store.
    /// </summary>
    /// <param name="ct">A token used to cancel the query.</param>
    /// <returns>The provider's petrol cards and statement history.</returns>
    Task<IReadOnlyList<PetrolCardBenefit>> GetPetrolCardsAsync(CancellationToken ct);

    /// <summary>
    /// Updates the recurring company limit on a provider-owned petrol card.
    /// </summary>
    /// <param name="petrolCardId">The provider-owned petrol-card identifier.</param>
    /// <param name="companyLimit">The non-negative recurring company limit.</param>
    /// <param name="ct">A token used to cancel the update.</param>
    Task UpdateLimitAsync(int petrolCardId, decimal companyLimit, CancellationToken ct);

    /// <summary>
    /// Gets the month associated with an imported provider statement.
    /// </summary>
    /// <param name="statementId">The provider-owned statement identifier.</param>
    /// <param name="ct">A token used to cancel the query.</param>
    /// <returns>The statement month.</returns>
    Task<DateTime> GetStatementMonthAsync(int statementId, CancellationToken ct);

    /// <summary>
    /// Associates a retained document with a provider-owned statement.
    /// </summary>
    /// <param name="statementId">The provider-owned statement identifier.</param>
    /// <param name="documentId">The retained document identifier.</param>
    /// <param name="ct">A token used to cancel the update.</param>
    Task LinkDocumentAsync(int statementId, int documentId, CancellationToken ct);
}
