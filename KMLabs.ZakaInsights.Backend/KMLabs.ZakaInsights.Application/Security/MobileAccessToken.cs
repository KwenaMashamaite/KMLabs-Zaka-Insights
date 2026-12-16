namespace KMLabs.ZakaInsights.Application.Security
{
    /// <summary>Defines the lifetime shared by native bearer issuance and rotation.</summary>
    internal static class MobileAccessToken
    {
        /// <summary>The maximum validity of a native access token after issuance.</summary>
        internal static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(2);
    }
}
