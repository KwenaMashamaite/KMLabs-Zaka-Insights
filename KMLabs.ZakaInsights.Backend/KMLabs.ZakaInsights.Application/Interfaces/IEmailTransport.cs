using KMLabs.ZakaInsights.Application.Models;

namespace KMLabs.ZakaInsights.Application.Interfaces;

/// <summary>Delivers a prepared email; queueing and retry policy belong to the caller.</summary>
public interface IEmailTransport
{
    /// <summary>The transport name recorded in delivery diagnostics.</summary>
    string DeliveryMethod { get; }

    Task SendAsync(EmailDeliveryMessage message, CancellationToken ct = default);
}
