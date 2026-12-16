using KMLabs.ZakaInsights.DTOs.Agent;

namespace KMLabs.ZakaInsights.Web.Features.Chat.Models
{
    /// <summary>
    /// Represents one user or assistant entry in the active financial chat.
    /// </summary>
    internal sealed class ChatConversationMessage
    {
        /// <summary>
        /// Creates a chat entry with its current delivery state.
        /// </summary>
        /// <param name="isUser">Whether the entry was submitted by the customer.</param>
        /// <param name="text">The message text.</param>
        /// <param name="response">The structured assistant response, when completed.</param>
        /// <param name="images">Images attached to the user message.</param>
        /// <param name="isPending">Whether the assistant is still generating this response.</param>
        /// <param name="errorMessage">A customer-facing response failure message.</param>
        public ChatConversationMessage(
            bool isUser,
            string text,
            FinancialChatResponse? response = null,
            IReadOnlyList<ChatImageAttachment>? images = null,
            bool isPending = false,
            string? errorMessage = null)
        {
            IsUser = isUser;
            Text = text;
            Response = response;
            Images = images ?? [];
            IsPending = isPending;
            ErrorMessage = errorMessage;
        }

        /// <summary>
        /// Gets whether the entry was submitted by the customer.
        /// </summary>
        public bool IsUser { get; }

        /// <summary>Whether replaying an interrupted prompt risks repeating a financial write.</summary>
        public bool WriteRetryBlocked { get; set; }

        /// <summary>
        /// Gets the message text.
        /// </summary>
        public string Text { get; }

        /// <summary>
        /// Gets the structured response when generation succeeds.
        /// </summary>
        public FinancialChatResponse? Response { get; private set; }

        /// <summary>
        /// Gets images attached to the user message.
        /// </summary>
        public IReadOnlyList<ChatImageAttachment> Images { get; }

        /// <summary>
        /// Gets whether this assistant entry is awaiting generation.
        /// </summary>
        public bool IsPending { get; private set; }

        /// <summary>
        /// Gets a customer-facing failure message when generation does not complete.
        /// </summary>
        public string? ErrorMessage { get; private set; }

        /// <summary>
        /// Completes this entry with a structured assistant response.
        /// </summary>
        /// <param name="response">The completed response.</param>
        public void Complete(FinancialChatResponse response)
        {
            Response = response;
            ErrorMessage = null;
            IsPending = false;
        }

        /// <summary>
        /// Completes this entry with a customer-facing failure.
        /// </summary>
        /// <param name="errorMessage">The failure details shown with the retry action.</param>
        public void Fail(string errorMessage)
        {
            Response = null;
            ErrorMessage = errorMessage;
            IsPending = false;
        }
    }
}
