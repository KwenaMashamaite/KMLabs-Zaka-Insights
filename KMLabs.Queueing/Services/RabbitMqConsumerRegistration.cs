using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace KMLabs.Queueing.Services
{
    internal sealed class RabbitMqConsumerRegistration : IAsyncDisposable
    {
        private readonly IModel _channel;
        private readonly string _consumerTag;
        private readonly ILogger _logger;

        public RabbitMqConsumerRegistration(IModel channel, string consumerTag, ILogger logger)
        {
            _channel = channel;
            _consumerTag = consumerTag;
            _logger = logger;
        }

        public ValueTask DisposeAsync()
        {
            if (_channel.IsOpen)
            {
                _channel.BasicCancel(_consumerTag);
            }

            _channel.Dispose();
            _logger.LogInformation("Stopped RabbitMQ consumer {ConsumerTag}.", _consumerTag);
            return ValueTask.CompletedTask;
        }
    }
}
