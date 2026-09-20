using KMLabs.ZakaInsights.Contracts.Events;
using Microsoft.Extensions.DependencyInjection;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <summary>
    /// Delivers integration events to handlers registered in the current dependency-injection scope.
    /// </summary>
    public sealed class IntegrationEventPublisher : IIntegrationEventPublisher
    {
        private readonly IServiceProvider _serviceProvider;

        /// <summary>
        /// Creates a new integration-event publisher.
        /// </summary>
        /// <param name="serviceProvider">The current scoped service provider.</param>
        public IntegrationEventPublisher(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        /// <inheritdoc />
        public async Task PublishAsync<TEvent>(
            TEvent integrationEvent,
            CancellationToken ct = default)
            where TEvent : IIntegrationEvent
        {
            var handlers = _serviceProvider.GetServices<IIntegrationEventHandler<TEvent>>();

            foreach (var handler in handlers)
            {
                await handler.HandleAsync(integrationEvent, ct);
            }
        }
    }
}
