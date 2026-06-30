using KMLabs.Queueing.Options;

namespace KMLabs.Queueing.Interfaces
{
    public interface IMessageQueueConsumer
    {
        Task<IAsyncDisposable> ConsumeAsync<TMessage>(
            string queueName,
            Func<TMessage, CancellationToken, Task> handler,
            QueueRetryOptions retryOptions,
            CancellationToken cancellationToken = default);
    }
}
