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

        /// <summary>
        /// Gets whether the verified request session belongs to a host-provisioned SuperAdmin.
        /// Background, delegated, and non-session contexts do not have this authority.
        /// </summary>
        bool IsSuperAdminSession => false;
    }
}
