namespace KMLabs.ZakaInsights.DataAccess.Security;

/// <summary>
/// Marks a database property for application-level authenticated encryption.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class EncryptedAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EncryptedAttribute"/> class.
    /// </summary>
    public EncryptedAttribute()
    {
    }
}
