using KMLabs.ZakaInsights.DTOs.Agent;

namespace KMLabs.ZakaInsights.Web.Clients
{
    /// <summary>
    /// Exchanges messages with the financial insights agent.
    /// </summary>
    public interface IAgentClient
    {
        /// <summary>
        /// Sends a message and returns semantic financial response blocks.
        /// </summary>
        /// <param name="message">The customer's message.</param>
        /// <param name="images">The images for the assistant to inspect.</param>
        /// <param name="sessionId">The optional session identifier used to continue a conversation.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The structured response and session identifier.</returns>
        Task<AgentChatResponse> SendAsync(
            string message,
            IReadOnlyList<AgentChatImage> images,
            string? sessionId,
            CancellationToken ct = default,
            Guid? turnId = null);

        /// <summary>
        /// Sends a message once while reporting safe activities from the same request.
        /// </summary>
        Task<AgentChatResponse> SendWithActivityAsync(
            string message,
            IReadOnlyList<AgentChatImage> images,
            string? sessionId,
            Action<string> onActivity,
            CancellationToken ct = default,
            Guid? turnId = null);

        /// <summary>Gets the current Financial Chat dictation capability.</summary>
        Task<ChatDictationCapabilities> GetDictationCapabilitiesAsync(CancellationToken ct = default);

        /// <summary>Submits a bounded recording for chat-only transcription.</summary>
        Task<ChatDictationResult> TranscribeAsync(Stream audio, CancellationToken ct = default);

        /// <summary>Gets the assistant identity configured on the backend.</summary>
        Task<FinancialChatIdentity> GetIdentityAsync(CancellationToken ct = default);

        /// <summary>Interrupts an owned turn and returns its reconciled outcome.</summary>
        Task<FinancialChatTurnStatus> InterruptTurnAsync(Guid turnId, CancellationToken ct = default);

        /// <summary>
        /// Gets persistent history availability and conversation summaries for the signed-in user.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The global persistence state and the user's retained conversations.</returns>
        Task<AgentChatHistoryState> GetHistoryAsync(CancellationToken ct = default);

        /// <summary>
        /// Gets the complete visible transcript for one retained conversation.
        /// </summary>
        /// <param name="sessionId">The opaque identifier of the conversation to retrieve.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The retained conversation and its ordered transcript entries.</returns>
        Task<AgentChatSession> GetSessionAsync(string sessionId, CancellationToken ct = default);

        /// <summary>
        /// Replaces the generated title of one retained conversation owned by the signed-in user.
        /// </summary>
        /// <param name="sessionId">The opaque identifier of the conversation to update.</param>
        /// <param name="title">The customer-selected title.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A task that represents the asynchronous title update.</returns>
        Task UpdateSessionTitleAsync(
            string sessionId,
            string title,
            CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes one retained conversation owned by the signed-in user.
        /// </summary>
        /// <param name="sessionId">The opaque identifier of the conversation to delete.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A task that represents the asynchronous deletion request.</returns>
        Task DeleteSessionAsync(string sessionId, CancellationToken ct = default);

        /// <summary>Deletes owned saved chats within a confirmed date range.</summary>
        /// <param name="request">The explicit date range and zone displayed to the user.</param>
        /// <param name="ct">Cancels the deletion request.</param>
        /// <returns>The number of deleted conversations confirmed by the server.</returns>
        Task<AgentWriteDecisionResult> DecideWriteAsync(string id, DecideAgentWriteApprovalRequest request,
            CancellationToken ct = default);

        /// <summary>Submits one decision for the complete group reviewed by the user.</summary>
        Task<AgentWriteGroupDecisionResult> DecideWriteGroupAsync(string id, DecideAgentWriteGroupRequest request,
            CancellationToken ct = default);

        Task<int> DeleteSessionRangeAsync(DeleteChatHistoryRangeRequest request, CancellationToken ct = default);
    }
}
