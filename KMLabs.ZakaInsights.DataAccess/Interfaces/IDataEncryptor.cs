using System.Security.Cryptography;

namespace KMLabs.ZakaInsights.DataAccess.Interfaces;

/// <summary>
/// Protects sensitive database values and creates non-reversible values for exact-match lookups.
/// </summary>
public interface IDataEncryptor
{
    /// <summary>
    /// Protects a plaintext value for storage when data encryption is enabled.
    /// </summary>
    /// <param name="plaintext">The plaintext value, or <c>null</c>.</param>
    /// <param name="purpose">The stable entity-property purpose that binds the ciphertext to its intended column.</param>
    /// <returns>
    /// Authenticated ciphertext when encryption is enabled; otherwise the supplied plaintext value.
    /// </returns>
    string? Protect(string? plaintext, string purpose);

    /// <summary>
    /// Resolves a protected database value while accepting legacy plaintext during encryption transitions.
    /// </summary>
    /// <param name="storedValue">The protected or legacy plaintext database value, or <c>null</c>.</param>
    /// <param name="purpose">The entity-property purpose used when the value was protected.</param>
    /// <returns>The original plaintext value, the legacy plaintext value, or <c>null</c>.</returns>
    /// <exception cref="CryptographicException">
    /// The value is malformed, its key is unavailable, its purpose does not match, or authentication fails.
    /// </exception>
    string? Unprotect(string? storedValue, string purpose);

    /// <summary>
    /// Creates the value persisted for an exact-match lookup field under the active encryption configuration.
    /// </summary>
    /// <param name="normalizedValue">The normalized plaintext value to index.</param>
    /// <param name="purpose">The stable purpose that separates this lookup from other indexed fields.</param>
    /// <returns>
    /// A keyed, non-reversible lookup value when encryption is enabled; otherwise the normalized plaintext value.
    /// </returns>
    string CreateLookup(string normalizedValue, string purpose);

    /// <summary>
    /// Creates lookup candidates for legacy plaintext and every retained encryption key.
    /// </summary>
    /// <param name="normalizedValue">The normalized plaintext value being queried.</param>
    /// <param name="purpose">The stable purpose used to create persisted lookup values.</param>
    /// <returns>A distinct collection of values suitable for an exact-match transition or key-rotation query.</returns>
    IReadOnlyCollection<string> CreateLookupCandidates(string normalizedValue, string purpose);
}
