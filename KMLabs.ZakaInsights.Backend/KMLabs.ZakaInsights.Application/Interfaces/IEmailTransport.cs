using KMLabs.ZakaInsights.Application.Models;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Delivers prepared email messages through a configured provider.
    /// </summary>
    public interface IEmailTransport
    {
        /// <summary>
        /// Gets the delivery method recorded in notification audits.
        /// </summary>
        string DeliveryMethod { get; }

        /// <summary>
        /// Sends a prepared email and its attachments to the provider.
        /// </summary>
        /// <param name="message">The recipient, content and optional attachments to deliver.</param>
        /// <param name="ct">The token used to cancel delivery.</param>
        /// <returns>A task that completes when the provider accepts the email.</returns>
        Task SendAsync(EmailDeliveryMessage message, CancellationToken ct = default);
    }
}
