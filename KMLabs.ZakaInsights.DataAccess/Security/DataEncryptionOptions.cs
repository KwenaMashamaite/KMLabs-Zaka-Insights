namespace KMLabs.ZakaInsights.DataAccess.Security;

/// <summary>
/// Configures application-level encryption for sensitive database columns.
/// </summary>
public sealed class DataEncryptionOptions
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DataEncryptionOptions"/> class.
    /// </summary>
    public DataEncryptionOptions()
    {
    }

    /// <summary>
    /// Gets the configuration section containing the database encryption settings.
    /// </summary>
    public const string SectionName = "DataEncryption";

    /// <summary>
    /// Gets or sets a value indicating whether marked plaintext values are encrypted before persistence.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the retained key used to protect new values and exact-match indexes.
    /// </summary>
    public string ActiveKeyId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Base64-encoded 256-bit encryption keys indexed by stable key identifier.
    /// </summary>
    /// <remarks>
    /// Retained keys remain necessary while ciphertext or backups protected by those keys must be readable.
    /// </remarks>
    public Dictionary<string, string> Keys { get; set; } = new(StringComparer.Ordinal);
}
