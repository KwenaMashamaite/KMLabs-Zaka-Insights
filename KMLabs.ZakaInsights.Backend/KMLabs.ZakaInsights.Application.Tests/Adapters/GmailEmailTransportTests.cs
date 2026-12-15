using KMLabs.Notifications.Options;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Services;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace KMLabs.ZakaInsights.Application.Tests.Adapters;

public sealed class GmailEmailTransportTests
{
    [Test]
    public void SendAsync_WithInvalidRecipientAddress_ThrowsBeforeSmtpConnection()
    {
        var transport = new GmailEmailTransport(
            OptionsFactory.Create(new EmailDeliveryOptions
            {
                FromAddress = "reports@example.com",
                FromName = "Zaka Insights"
            }),
            OptionsFactory.Create(new SmtpEmailOptions
            {
                Host = "localhost",
                Port = 25,
                Username = string.Empty,
                Password = string.Empty
            }));
        var message = new EmailDeliveryMessage(
            "not-an-email",
            "Customer",
            "Subject",
            "<p>Body</p>",
            []);

        Assert.ThrowsAsync<FormatException>(() => transport.SendAsync(message));
    }
}
