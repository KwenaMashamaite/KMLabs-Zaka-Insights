using System.Threading.Channels;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models.Budgets;

namespace KMLabs.ZakaInsights.Application.Services;

/// <inheritdoc />
public sealed class BudgetFinalizationWorkQueue : IBudgetFinalizationWorkQueue
{
    private readonly Channel<BudgetFinalizationWorkItem> _channel =
        Channel.CreateUnbounded<BudgetFinalizationWorkItem>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

    /// <inheritdoc />
    public void Enqueue(BudgetFinalizationWorkItem workItem)
    {
        ArgumentNullException.ThrowIfNull(workItem);
        if (!_channel.Writer.TryWrite(workItem))
        {
            throw new InvalidOperationException("The finalized budget could not be queued for processing.");
        }
    }

    /// <inheritdoc />
    public ValueTask<BudgetFinalizationWorkItem> DequeueAsync(CancellationToken ct = default) =>
        _channel.Reader.ReadAsync(ct);
}
