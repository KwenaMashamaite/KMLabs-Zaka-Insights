namespace KMLabs.ZakaInsights.Application.Security
{
    /// <summary>
    /// Provides information about the current authenticated user.
    /// </summary>
    public interface ICurrentUserContext
    {
        /// <summary>
        /// Gets the authenticated user's account identifier.
        /// </summary>
        string UserId { get; }
    }
}
