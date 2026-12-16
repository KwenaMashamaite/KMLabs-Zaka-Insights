using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Domain.Settings;

namespace KMLabs.ZakaInsights.Agents.Interfaces
{
    /// <summary>
    /// Defines storage operations for user-owned chat session state.
    /// </summary>
    public interface IChatHistoryStore
    {
        /// <summary>
        /// Gets whether the implementation retains session state across application restarts.
        /// </summary>
        bool IsPersistent { get; }

        /// <summary>
        /// Creates a new user-owned chat session using the supplied initial state.
        /// </summary>
        /// <param name="session">The complete initial state, including its owner and identifier.</param>
        /// <param name="ct">The token used to cancel the storage operation.</param>
        /// <returns>A task that represents the asynchronous create operation.</returns>
        /// <exception cref="InvalidOperationException">A session with the same identifier already exists.</exception>
        Task CreateAsync(ChatHistorySessionState session, CancellationToken ct = default);

        /// <summary>
        /// Retrieves a chat session after verifying that it belongs to the supplied user.
        /// </summary>
        /// <param name="userId">The authenticated identifier of the expected session owner.</param>
        /// <param name="sessionId">The opaque identifier of the session to retrieve.</param>
        /// <param name="ct">The token used to cancel the storage operation.</param>
        /// <returns>The owned session state, or <see langword="null"/> when the session does not exist.</returns>
        /// <exception cref="UnauthorizedAccessException">The session exists but belongs to another user.</exception>
        Task<ChatHistorySessionState?> GetAsync(
            string userId,
            string sessionId,
            CancellationToken ct = default);

        /// <summary>
        /// Replaces the mutable state of an existing session while preserving its ownership.
        /// </summary>
        /// <param name="session">The complete session state to save.</param>
        /// <param name="ct">The token used to cancel the storage operation.</param>
        /// <returns>A task that represents the asynchronous save operation.</returns>
        /// <exception cref="InvalidOperationException">The session no longer exists.</exception>
        /// <exception cref="UnauthorizedAccessException">The supplied owner does not own the stored session.</exception>
        Task SaveAsync(ChatHistorySessionState session, CancellationToken ct = default);

        /// <summary>
        /// Lists the supplied user's sessions in descending order of latest activity.
        /// </summary>
        /// <param name="userId">The authenticated owner whose sessions are requested.</param>
        /// <param name="ct">The token used to cancel the storage operation.</param>
        /// <returns>The user's sessions, or an empty collection when none exist.</returns>
        Task<IReadOnlyList<ChatHistorySessionState>> ListAsync(
            string userId,
            CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes a session after verifying ownership.
        /// </summary>
        /// <param name="userId">The authenticated identifier of the expected session owner.</param>
        /// <param name="sessionId">The opaque identifier of the session to delete.</param>
        /// <param name="ct">The token used to cancel the storage operation.</param>
        /// <returns><see langword="true"/> when a session was deleted; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="UnauthorizedAccessException">The session exists but belongs to another user.</exception>
        Task<bool> DeleteAsync(string userId, string sessionId, CancellationToken ct = default);

        /// <summary>Deletes only the owner's retained sessions whose latest activity falls in a UTC interval.</summary>
        /// <param name="userId">The authenticated conversation owner.</param>
        /// <param name="startUtc">The inclusive UTC boundary.</param>
        /// <param name="endExclusiveUtc">The exclusive UTC boundary.</param>
        /// <param name="ct">Cancels the storage operation.</param>
        /// <returns>The number of sessions deleted.</returns>
        Task<int> DeleteByActivityRangeAsync(string userId, DateTime startUtc, DateTime endExclusiveUtc, CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes sessions older than one user's selected retention period.
        /// </summary>
        /// <param name="userId">The authenticated owner whose retention policy is being enforced.</param>
        /// <param name="retentionPeriod">The maximum age measured from each session's latest activity.</param>
        /// <param name="ct">The token used to cancel the deletion operation.</param>
        /// <returns>A task that represents the asynchronous deletion operation.</returns>
        Task DeleteExpiredAsync(
            string userId,
            ChatHistoryRetentionPeriod retentionPeriod,
            CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes sessions that have expired under each owner's saved retention setting.
        /// </summary>
        /// <param name="ct">The token used to cancel the deletion operation.</param>
        /// <returns>A task that represents the asynchronous cleanup operation.</returns>
        Task DeleteAllExpiredAsync(CancellationToken ct = default);
    }
}
