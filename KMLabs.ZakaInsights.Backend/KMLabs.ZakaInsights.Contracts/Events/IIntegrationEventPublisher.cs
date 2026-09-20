namespace KMLabs.ZakaInsights.Contracts.Events
{
    /// <summary>
    /// Publishes integration events to the handlers registered in the current application scope.
    /// </summary>
    public interface IIntegrationEventPublisher
    {
        /// <summary>
        /// Publishes an event after the operation that produced it has completed successfully.
        /// </summary>
        /// <typeparam name="TEvent">The event type.</typeparam>
        /// <param name="integrationEvent">The event to publish.</param>
        /// <param name="ct">A token used to cancel event delivery.</param>
        Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken ct = default)
            where TEvent : IIntegrationEvent;
    }
}
