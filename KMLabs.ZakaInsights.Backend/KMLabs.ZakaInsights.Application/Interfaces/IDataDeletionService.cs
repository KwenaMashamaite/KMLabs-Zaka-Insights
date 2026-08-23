namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Deletes all data owned by an account.
    /// </summary>
    public interface IDataDeletionService
    {
        /// <summary>
        /// Permanently deletes all data owned by the supplied account.
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A task that completes when the account data has been deleted.</returns>
        Task DeleteUserDataAsync(string userId, CancellationToken ct = default);
    }
}
