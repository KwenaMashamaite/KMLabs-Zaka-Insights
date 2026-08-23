namespace KMLabs.ZakaInsights.Application.Security
{
    /// <summary>
    /// Provides a user context for application work performed outside an HTTP request.
    /// </summary>
    public interface IUserExecutionContext
    {
        /// <summary>
        /// Begins an application operation for the specified user.
        /// </summary>
        /// <param name="userId">The account identifier used by the operation.</param>
        /// <returns>A scope that restores the previous user context when disposed.</returns>
        IDisposable BeginScope(string userId);
    }
}
