using System.Globalization;
using System.Text.Json;
using KMLabs.Queueing.Interfaces;
using KMLabs.Queueing.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace KMLabs.Queueing.Services
{
    public sealed class RabbitMqMessageQueue : IMessageQueuePublisher, IMessageQueueConsumer, IDisposable
    {
        private const string RetryCountHeader = "x-kmlabs-retry-count";
        private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

        private readonly RabbitMqConnectionOptions _options;
        private readonly ILogger<RabbitMqMessageQueue> _logger;
        private readonly object _connectionLock = new();
        private IConnection? _connection;

        public RabbitMqMessageQueue(
            IOptions<RabbitMqConnectionOptions> options,
            ILogger<RabbitMqMessageQueue> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        public Task PublishAsync<TMessage>(
            string queueName,
            TMessage message,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var channel = CreateChannel();
            DeclareQueue(channel, queueName);

            var body = JsonSerializer.SerializeToUtf8Bytes(message, SerializerOptions);
            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.ContentType = "application/json";
            properties.MessageId = Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture);
            properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

            channel.BasicPublish(
                exchange: string.Empty,
                routingKey: queueName,
                mandatory: true,
                basicProperties: properties,
                body: body);

            _logger.LogInformation(
                "Published message {MessageId} to RabbitMQ queue {QueueName}.",
                properties.MessageId,
                queueName);

            return Task.CompletedTask;
        }

        public Task<IAsyncDisposable> ConsumeAsync<TMessage>(
            string queueName,
            Func<TMessage, CancellationToken, Task> handler,
            QueueRetryOptions retryOptions,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var channel = CreateChannel();
            DeclareQueueSet(channel, queueName);
            channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.Received += async (_, args) =>
            {
                var retryCount = GetRetryCount(args.BasicProperties.Headers);

                try
                {
                    var message = JsonSerializer.Deserialize<TMessage>(args.Body.Span, SerializerOptions)
                        ?? throw new InvalidOperationException("RabbitMQ message body was empty.");

                    await handler(message, cancellationToken);
                    channel.BasicAck(args.DeliveryTag, multiple: false);

                    _logger.LogInformation(
                        "Processed message {MessageId} from RabbitMQ queue {QueueName}.",
                        args.BasicProperties.MessageId,
                        queueName);
                }
                catch (Exception ex)
                {
                    HandleFailure(channel, queueName, args, retryOptions, retryCount, ex);
                }
            };

            var consumerTag = channel.BasicConsume(queueName, autoAck: false, consumer);

            _logger.LogInformation(
                "Started RabbitMQ consumer {ConsumerTag} for queue {QueueName}.",
                consumerTag,
                queueName);

            return Task.FromResult<IAsyncDisposable>(new RabbitMqConsumerRegistration(channel, consumerTag, _logger));
        }

        public void Dispose()
        {
            _connection?.Dispose();
        }

        private IModel CreateChannel()
        {
            return GetConnection().CreateModel();
        }

        private IConnection GetConnection()
        {
            if (_connection?.IsOpen == true)
            {
                return _connection;
            }

            lock (_connectionLock)
            {
                if (_connection?.IsOpen == true)
                {
                    return _connection;
                }

                var factory = new ConnectionFactory
                {
                    HostName = _options.HostName,
                    Port = _options.Port,
                    UserName = _options.UserName,
                    Password = _options.Password,
                    VirtualHost = _options.VirtualHost,
                    ClientProvidedName = _options.ClientProvidedName,
                    DispatchConsumersAsync = true,
                    AutomaticRecoveryEnabled = true
                };

                _connection = factory.CreateConnection();
                _logger.LogInformation(
                    "Connected to RabbitMQ host {HostName}:{Port} using virtual host {VirtualHost}.",
                    _options.HostName,
                    _options.Port,
                    _options.VirtualHost);

                return _connection;
            }
        }

        private static void DeclareQueueSet(IModel channel, string queueName)
        {
            DeclareQueue(channel, queueName);
            DeclareQueue(channel, RetryQueueName(queueName), new Dictionary<string, object>
            {
                ["x-dead-letter-exchange"] = string.Empty,
                ["x-dead-letter-routing-key"] = queueName
            });
            DeclareQueue(channel, DeadLetterQueueName(queueName));
        }

        private static void DeclareQueue(
            IModel channel,
            string queueName,
            IDictionary<string, object>? arguments = null)
        {
            channel.QueueDeclare(
                queue: queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: arguments);
        }

        private void HandleFailure(
            IModel channel,
            string queueName,
            BasicDeliverEventArgs args,
            QueueRetryOptions retryOptions,
            int retryCount,
            Exception exception)
        {
            var nextRetryCount = retryCount + 1;

            if (retryCount >= retryOptions.MaxRetries)
            {
                PublishRaw(
                    channel,
                    DeadLetterQueueName(queueName),
                    args,
                    retryCount,
                    expiration: null);

                channel.BasicAck(args.DeliveryTag, multiple: false);

                _logger.LogError(
                    exception,
                    "Message {MessageId} from RabbitMQ queue {QueueName} failed after {RetryCount} retries and was moved to {DeadLetterQueue}.",
                    args.BasicProperties.MessageId,
                    queueName,
                    retryCount,
                    DeadLetterQueueName(queueName));

                return;
            }

            PublishRaw(
                channel,
                RetryQueueName(queueName),
                args,
                nextRetryCount,
                ((int)retryOptions.RetryDelay.TotalMilliseconds).ToString(CultureInfo.InvariantCulture));

            channel.BasicAck(args.DeliveryTag, multiple: false);

            _logger.LogWarning(
                exception,
                "Message {MessageId} from RabbitMQ queue {QueueName} failed. Retry {RetryCount} of {MaxRetries} scheduled after {RetryDelay}.",
                args.BasicProperties.MessageId,
                queueName,
                nextRetryCount,
                retryOptions.MaxRetries,
                retryOptions.RetryDelay);
        }

        private static void PublishRaw(
            IModel channel,
            string queueName,
            BasicDeliverEventArgs args,
            int retryCount,
            string? expiration)
        {
            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.ContentType = args.BasicProperties.ContentType;
            properties.MessageId = args.BasicProperties.MessageId;
            properties.Timestamp = args.BasicProperties.Timestamp;
            properties.Headers = CopyHeaders(args.BasicProperties.Headers);
            properties.Headers[RetryCountHeader] = retryCount;
            properties.Expiration = expiration;

            channel.BasicPublish(
                exchange: string.Empty,
                routingKey: queueName,
                mandatory: true,
                basicProperties: properties,
                body: args.Body);
        }

        private static Dictionary<string, object> CopyHeaders(IDictionary<string, object>? headers)
        {
            return headers == null
                ? new Dictionary<string, object>()
                : new Dictionary<string, object>(headers);
        }

        private static int GetRetryCount(IDictionary<string, object>? headers)
        {
            if (headers == null || !headers.TryGetValue(RetryCountHeader, out var value))
            {
                return 0;
            }

            return value switch
            {
                int count => count,
                long count => (int)count,
                byte[] bytes when int.TryParse(System.Text.Encoding.UTF8.GetString(bytes), out var count) => count,
                _ => 0
            };
        }

        private static string RetryQueueName(string queueName) => $"{queueName}.retry";

        private static string DeadLetterQueueName(string queueName) => $"{queueName}.dead";
    }
}
