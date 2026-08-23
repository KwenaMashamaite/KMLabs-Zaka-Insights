namespace KMLabs.ZakaInsights.DataAccess.Auth.Entities;

/// <summary>
/// Records the encryption state last applied to existing database values.
/// </summary>
public sealed class DataEncryptionState
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DataEncryptionState"/> class.
    /// </summary>
    public DataEncryptionState()
    {
    }

    /// <summary>
    /// Gets or sets the singleton state row identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether existing protected columns were last rewritten as ciphertext.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets the active key identifier used by the most recently completed rewrite.
    /// </summary>
    public string ActiveKeyId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the protected-column schema version completed by the most recent rewrite.
    /// </summary>
    public int SchemaVersion { get; set; }

    /// <summary>
    /// Gets or sets the UTC time at which the most recent rewrite completed successfully.
    /// </summary>
    public DateTime AppliedAtUtc { get; set; }
}
