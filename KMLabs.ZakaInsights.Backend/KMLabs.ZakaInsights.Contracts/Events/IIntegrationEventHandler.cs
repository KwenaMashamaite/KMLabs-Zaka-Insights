namespace KMLabs.ZakaInsights.Contracts.Events
{
    /// <summary>
    /// Handles a specific domain event.
    /// </summary>
    /// <typeparam name="TEvent">The event type.</typeparam>
    public interface IIntegrationEventHandler<in TEvent>
        where TEvent : IIntegrationEvent
    {
        /// <summary>
        /// Handles the supplied event.
        /// </summary>
        /// <param name="integrationEvent">The event to handle.</param>
        /// <param name="ct">A token used to cancel event handling.</param>
        Task HandleAsync(TEvent integrationEvent, CancellationToken ct = default);
    }
}
