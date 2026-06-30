using KMLabs.Notifications.Models;

namespace KMLabs.Notifications.Interfaces
{
    public interface IEmailSender
    {
        Task SendAsync(EmailMessage message, CancellationToken ct = default);
    }
}
