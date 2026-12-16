namespace KMLabs.ZakaInsights.Application.Models
{
    /// <summary>Identifies the server-selected access-token policy for an authenticated client.</summary>
    public enum AuthClient
    {
        /// <summary>The existing web and legacy API policy.</summary>
        Legacy,

        /// <summary>The native app policy for a bearer paired with a refresh session.</summary>
        Mobile
    }
}
