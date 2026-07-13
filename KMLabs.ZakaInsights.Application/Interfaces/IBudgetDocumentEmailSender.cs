using KMLabs.ZakaInsights.Application.Models;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Sends a budget document to a user by email.
    /// </summary>
    public interface IBudgetDocumentEmailSender
    {
        /// <summary>
        /// Sends budget documents as email attachments.
        /// </summary>
        /// <param name="email">The recipient email address.</param>
        /// <param name="name">The recipient display name.</param>
        /// <param name="subject">The email subject.</param>
        /// <param name="htmlBody">The HTML email content.</param>
        /// <param name="documents">The documents to attach.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        Task SendAsync(
            string email,
            string name,
            string subject,
            string htmlBody,
            IReadOnlyCollection<GeneratedDocument> documents,
            CancellationToken ct = default);
    }
}
