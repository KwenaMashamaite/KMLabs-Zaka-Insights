namespace KMLabs.Queueing.Interfaces
{
    public interface IMessageQueuePublisher
    {
        Task PublishAsync<TMessage>(
            string queueName,
            TMessage message,
            CancellationToken cancellationToken = default);
    }
}
