namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>
    /// Indicates whether the signed-in user has configured document protection.
    /// </summary>
    /// <param name="IsSet">Whether a document password is configured.</param>
    public sealed record DocumentPasswordStatus(bool IsSet);
}
