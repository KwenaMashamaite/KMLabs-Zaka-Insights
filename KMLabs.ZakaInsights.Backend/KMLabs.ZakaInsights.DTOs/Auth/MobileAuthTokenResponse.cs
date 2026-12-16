namespace KMLabs.ZakaInsights.DTOs.Auth
{
    /// <summary>Credentials and account profile for the native app's secure device storage.</summary>
    /// <param name="AccessToken">Short-lived bearer credential.</param>
    /// <param name="ExpiresAt">UTC access-token expiry.</param>
    /// <param name="Profile">The account that owns the session.</param>
    /// <param name="RefreshToken">The current single-use refresh credential.</param>
    /// <param name="RefreshExpiresAt">The absolute UTC expiry of the refresh session.</param>
    public sealed record MobileAuthTokenResponse(
        string AccessToken,
        DateTime ExpiresAt,
        AuthProfile Profile,
        string RefreshToken,
        DateTime RefreshExpiresAt);
}
