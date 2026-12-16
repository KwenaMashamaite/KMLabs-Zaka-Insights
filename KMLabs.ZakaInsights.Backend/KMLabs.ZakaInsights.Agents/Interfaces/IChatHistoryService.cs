using KMLabs.ZakaInsights.Domain.Settings;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Interfaces
{
    /// <summary>
    /// Manages user-owned AI conversations independently of their storage mechanism.
    /// </summary>
    public interface IChatHistoryService
    {
        /// <summary>
        /// Gets whether the configured store retains conversations across application restarts.
        /// </summary>
        bool PersistentStorageEnabled { get; }

        /// <summary>
        /// Creates an empty conversation owned by the authenticated user.
        /// </summary>
        /// <param name="userId">The authenticated owner identifier.</param>
        /// <param name="ct">The token used to cancel session creation.</param>
        /// <returns>The opaque identifier assigned to the new conversation.</returns>
        Task<string> CreateAsync(string userId, CancellationToken ct = default);

        /// <summary>
        /// Reads the model-facing message history for an owned conversation.
        /// </summary>
        /// <param name="userId">The authenticated owner identifier.</param>
        /// <param name="sessionId">The opaque conversation identifier.</param>
        /// <param name="ct">The token used to cancel the read operation.</param>
        /// <returns>The ordered agent messages, or <see langword="null"/> when the conversation does not exist.</returns>
        /// <exception cref="UnauthorizedAccessException">The conversation belongs to another user.</exception>
        Task<IReadOnlyList<ChatMessage>?> ReadAsync(
            string userId,
            string sessionId,
            CancellationToken ct = default);

        /// <summary>
        /// Appends request and response messages used to continue an owned agent conversation.
        /// </summary>
        /// <param name="userId">The authenticated owner identifier.</param>
        /// <param name="sessionId">The opaque conversation identifier.</param>
        /// <param name="messages">The ordered model-facing messages to append.</param>
        /// <param name="ct">The token used to cancel the save operation.</param>
        /// <returns>A task that represents the asynchronous append operation.</returns>
        /// <exception cref="InvalidOperationException">The conversation no longer exists.</exception>
        /// <exception cref="UnauthorizedAccessException">The conversation belongs to another user.</exception>
        Task AppendAsync(
            string userId,
            string sessionId,
            IEnumerable<ChatMessage> messages,
            CancellationToken ct = default);

        /// <summary>
        /// Appends a completed customer prompt and structured assistant response to the visible transcript.
        /// </summary>
        /// <param name="userId">The authenticated owner identifier.</param>
        /// <param name="sessionId">The opaque conversation identifier.</param>
        /// <param name="prompt">The submitted customer prompt, which may be empty for an image-only message.</param>
        /// <param name="images">The images submitted with the prompt.</param>
        /// <param name="response">The completed structured financial response.</param>
        /// <param name="ct">The token used to cancel the save operation.</param>
        /// <returns>A task that represents the asynchronous append operation.</returns>
        /// <exception cref="InvalidOperationException">The conversation no longer exists.</exception>
        /// <exception cref="UnauthorizedAccessException">The conversation belongs to another user.</exception>
        Task AppendTranscriptTurnAsync(
            string userId,
            string sessionId,
            string prompt,
            IReadOnlyList<AgentChatImage> images,
            FinancialChatResponse response,
            CancellationToken ct = default);

        /// <summary>
        /// Lists retained conversations available to the authenticated user.
        /// </summary>
        /// <param name="userId">The authenticated owner identifier.</param>
        /// <param name="ct">The token used to cancel the read operation.</param>
        /// <returns>Conversation summaries ordered by latest activity, or an empty collection when persistence is disabled.</returns>
        Task<IReadOnlyList<AgentChatSessionSummary>> ListAsync(string userId, CancellationToken ct = default);

        /// <summary>
        /// Gets the customer-visible transcript for an owned retained conversation.
        /// </summary>
        /// <param name="userId">The authenticated owner identifier.</param>
        /// <param name="sessionId">The opaque conversation identifier.</param>
        /// <param name="ct">The token used to cancel the read operation.</param>
        /// <returns>The retained conversation, or <see langword="null"/> when it is unavailable.</returns>
        /// <exception cref="UnauthorizedAccessException">The conversation belongs to another user.</exception>
        Task<AgentChatSession?> GetTranscriptAsync(string userId, string sessionId, CancellationToken ct = default);

        /// <summary>
        /// Replaces the generated title of an owned conversation with a customer-selected title.
        /// </summary>
        /// <param name="userId">The authenticated owner identifier.</param>
        /// <param name="sessionId">The opaque conversation identifier.</param>
        /// <param name="title">The non-empty customer-visible title, limited to 70 characters.</param>
        /// <param name="ct">The token used to cancel the update operation.</param>
        /// <returns><see langword="true"/> when the conversation title was updated; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentException">The title is empty or exceeds the supported length.</exception>
        /// <exception cref="UnauthorizedAccessException">The conversation belongs to another user.</exception>
        Task<bool> UpdateTitleAsync(
            string userId,
            string sessionId,
            string title,
            CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes an owned conversation from the configured store.
        /// </summary>
        /// <param name="userId">The authenticated owner identifier.</param>
        /// <param name="sessionId">The opaque conversation identifier.</param>
        /// <param name="ct">The token used to cancel the deletion operation.</param>
        /// <returns><see langword="true"/> when a conversation was deleted; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="UnauthorizedAccessException">The conversation belongs to another user.</exception>
        Task<bool> DeleteAsync(string userId, string sessionId, CancellationToken ct = default);

        /// <summary>Deletes only the owner's retained sessions whose latest activity falls in a UTC interval.</summary>
        /// <param name="userId">The authenticated conversation owner.</param>
        /// <param name="startUtc">The inclusive UTC boundary.</param>
        /// <param name="endExclusiveUtc">The exclusive UTC boundary.</param>
        /// <param name="ct">Cancels the storage operation.</param>
        /// <returns>The number of sessions deleted.</returns>
        Task<int> DeleteByActivityRangeAsync(string userId, DateTime startUtc, DateTime endExclusiveUtc, CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes a user's conversations that fall outside the selected retention period.
        /// </summary>
        /// <param name="userId">The authenticated owner identifier.</param>
        /// <param name="retentionPeriod">The retention duration to enforce.</param>
        /// <param name="ct">The token used to cancel the deletion operation.</param>
        /// <returns>A task that represents the asynchronous deletion operation.</returns>
        Task DeleteExpiredAsync(string userId, ChatHistoryRetentionPeriod retentionPeriod, CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes all conversations expired under their respective owners' settings.
        /// </summary>
        /// <param name="ct">The token used to cancel the cleanup operation.</param>
        /// <returns>A task that represents the asynchronous cleanup operation.</returns>
        Task DeleteAllExpiredAsync(CancellationToken ct = default);
    }
}
