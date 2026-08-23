namespace KMLabs.ZakaInsights.DataAccess.Interfaces;

/// <summary>
/// Synchronizes existing protected database values with the configured encryption state.
/// </summary>
public interface IDataEncryptionMigrationService
{
    /// <summary>
    /// Rewrites existing protected columns and lookup values when encryption is enabled, disabled, or rotated.
    /// </summary>
    /// <param name="cancellationToken">A token used to cancel the database rewrite.</param>
    /// <returns>A task that completes when all affected schemas and the persisted encryption state are synchronized.</returns>
    /// <remarks>
    /// The operation is idempotent for an unchanged encryption state. Cancellation or failure prevents the new state
    /// from being recorded so a subsequent startup can retry the rewrite.
    /// </remarks>
    Task ApplyAsync(CancellationToken cancellationToken = default);
}
