using KMLabs.ZakaInsights.DTOs.Auth;
using KMLabs.ZakaInsights.Application.Models.Auth;

namespace KMLabs.ZakaInsights.Application.Interfaces;

/// <summary>
/// Issues, validates, rotates, and removes personal access tokens.
/// </summary>
public interface IPersonalAccessTokenService
{
    /// <summary>
    /// Gets personal access tokens owned by an account without exposing their secrets.
    /// </summary>
    /// <param name="userId">The account identifier.</param>
    /// <param name="ct">A token used to cancel the request.</param>
    /// <returns>The account's personal access token metadata ordered by creation date.</returns>
    Task<IReadOnlyList<PersonalAccessToken>> GetAllAsync(
        string userId,
        CancellationToken ct = default);

    /// <summary>
    /// Gets personal access token metadata owned by an account.
    /// </summary>
    /// <param name="userId">The account identifier.</param>
    /// <param name="id">The personal access token identifier.</param>
    /// <param name="ct">A token used to cancel the request.</param>
    /// <returns>The requested personal access token metadata.</returns>
    /// <exception cref="InvalidOperationException">The token does not exist or belongs to another account.</exception>
    Task<PersonalAccessToken> GetAsync(
        string userId,
        int id,
        CancellationToken ct = default);

    /// <summary>
    /// Creates a personal access token with granular budget permissions.
    /// </summary>
    /// <param name="userId">The account identifier.</param>
    /// <param name="request">The token name, permissions, and optional expiry.</param>
    /// <param name="ct">A token used to cancel the request.</param>
    /// <returns>The token metadata and secret. The secret is returned only by this operation.</returns>
    /// <exception cref="InvalidOperationException">The name, permissions, or expiry are invalid.</exception>
    Task<IssuedPersonalAccessToken> CreateAsync(
        string userId,
        CreatePersonalAccessTokenRequest request,
        CancellationToken ct = default);

    /// <summary>
    /// Invalidates a personal access token secret and issues a replacement with the same permissions and lifetime.
    /// </summary>
    /// <param name="userId">The account identifier.</param>
    /// <param name="id">The personal access token identifier.</param>
    /// <param name="ct">A token used to cancel the request.</param>
    /// <returns>The token metadata and replacement secret. The replacement secret is returned only by this operation.</returns>
    /// <exception cref="InvalidOperationException">The token does not exist or belongs to another account.</exception>
    Task<IssuedPersonalAccessToken> RotateAsync(
        string userId,
        int id,
        CancellationToken ct = default);

    /// <summary>
    /// Permanently deletes a personal access token and invalidates its secret.
    /// </summary>
    /// <param name="userId">The account identifier.</param>
    /// <param name="id">The personal access token identifier.</param>
    /// <param name="ct">A token used to cancel the request.</param>
    /// <exception cref="InvalidOperationException">The token does not exist or belongs to another account.</exception>
    Task DeleteAsync(
        string userId,
        int id,
        CancellationToken ct = default);

    /// <summary>
    /// Validates a personal access token secret and records its latest use.
    /// </summary>
    /// <param name="secret">The complete personal access token secret.</param>
    /// <param name="ct">A token used to cancel the request.</param>
    /// <returns>The account and granular permissions when the secret is valid; otherwise <see langword="null"/>.</returns>
    Task<ValidatedPersonalAccessToken?> ValidateAsync(
        string secret,
        CancellationToken ct = default);

    /// <summary>
    /// Validates a personal access token against the exact permissions required by a trusted integration.
    /// </summary>
    /// <param name="secret">The complete personal access token secret.</param>
    /// <param name="requiredPermissions">The granular permission scopes required by the integration.</param>
    /// <param name="ct">A token used to cancel the request.</param>
    /// <returns>The token validity, granted permissions, and any required permissions that are missing.</returns>
    /// <exception cref="InvalidOperationException">No required permission was specified.</exception>
    Task<PersonalAccessTokenValidationResult> ValidateRequirementsAsync(
        string secret,
        IReadOnlyCollection<PersonalAccessTokenPermission> requiredPermissions,
        CancellationToken ct = default);
}
