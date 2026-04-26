using KMLabs.ZakaInsights.Application.Models;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Sends application email messages.
    /// </summary>
    public interface IEmailSender
    {
        /// <summary>
        /// Sends an email message.
        /// </summary>
        /// <param name="message">The message to send.</param>
        /// <param name="ct">A token used to cancel the send operation.</param>
        /// <returns>A task that completes when the message has been sent.</returns>
        Task SendAsync(EmailMessage message, CancellationToken ct = default);
    }
}
