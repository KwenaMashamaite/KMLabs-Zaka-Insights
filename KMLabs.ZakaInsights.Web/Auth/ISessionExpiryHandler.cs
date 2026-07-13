namespace KMLabs.ZakaInsights.Web.Auth
{
    /// <summary>
    /// Handles API responses that indicate the signed-in user's access token is no longer valid.
    /// </summary>
    public interface ISessionExpiryHandler
    {
        /// <summary>
        /// Navigates through the session-expiry endpoint so the authentication cookie is cleared before sign-in.
        /// </summary>
        /// <returns>A task that completes after the redirect has been initiated.</returns>
        Task HandleAsync();
    }
}
