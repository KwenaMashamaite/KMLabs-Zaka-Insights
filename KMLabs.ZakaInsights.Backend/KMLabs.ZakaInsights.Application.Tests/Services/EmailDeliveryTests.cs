using System.Net;
using System.Text.Json;
using KMLabs.Auditing;
using KMLabs.Notifications.Interfaces;
using KMLabs.Notifications.Models;
using KMLabs.Queueing.Interfaces;
using KMLabs.Queueing.Models;
using KMLabs.Queueing.Options;
using KMLabs.Notifications.Services;
using KMLabs.ZakaInsights.Application.Extensions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class EmailDeliveryTests
{
    [TestCase(null, true)]
    [TestCase("gMaIl", false)]
    [TestCase("rEsEnD", true)]
    [TestCase("Resend", false)]
    public void RegistersExactlyOneSelectedWorkerWithoutChangingThePublisher(string? provider, bool processQueue)
    {
        var resend = string.Equals(provider, "Resend", StringComparison.OrdinalIgnoreCase);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEmailDelivery(Config(provider), processQueue);

        Assert.That(services.Where(service => service.ServiceType == typeof(IEmailSender))
            .Select(service => service.ImplementationType), Is.EqualTo(new[] { typeof(QueuedEmailSender) }));
        Assert.That(services.Where(service => service.ServiceType == typeof(IHostedService))
            .Select(service => service.ImplementationType),
            Is.EqualTo(processQueue
                ? new[] { typeof(EmailDeliveryWorker) }
                : Array.Empty<Type>()));

        using var container = services.BuildServiceProvider();
        using var scope = container.CreateScope();
        Assert.That(scope.ServiceProvider.GetRequiredService<IBudgetDocumentEmailSender>().GetType(),
            Is.EqualTo(typeof(BudgetDocumentEmailSender)));
        Assert.That(scope.ServiceProvider.GetRequiredService<IEmailTransport>().GetType(),
            Is.EqualTo(resend ? typeof(ResendEmailTransport) : typeof(GmailEmailTransport)));
    }

    [Test]
    public void RejectsUnsupportedProviderAndRequiresKeyOnlyForResend()
    {
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddEmailDelivery(Config("other"), true));
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEmailDelivery(Config("Resend", string.Empty), true);
        using var container = services.BuildServiceProvider();

        var error = Assert.Throws<OptionsValidationException>(() =>
            _ = container.GetRequiredService<IOptions<ResendEmailOptions>>().Value);
        Assert.That(error!.Message, Does.Contain("Email:ResendApiKey"));
    }

    [Test]
    public async Task SendsQueuedHtmlOverHttpsWithStableRetryKey()
    {
        using var handler = new RecordingHandler();
        using var client = Client(handler);
        var sender = Sender(client);
        var message = new EmailDeliveryMessage("user@example.test", "Test user", "Verification", "<p>Sample code</p>", [], Guid.NewGuid());

        await sender.SendAsync(message);
        await sender.SendAsync(message);

        Assert.Multiple(() =>
        {
            Assert.That(handler.Uri?.AbsoluteUri, Is.EqualTo("https://api.resend.com/emails"));
            Assert.That(handler.Authorization, Is.EqualTo("Bearer test-key"));
            Assert.That(handler.IdempotencyKeys, Is.EqualTo(Enumerable.Repeat($"zakainsights-email/{message.NotificationId:D}", 2)));
            Assert.That(handler.Payload.GetProperty("from").GetString(), Is.EqualTo("ZakaInsights <sender@example.test>"));
            Assert.That(handler.Payload.GetProperty("to")[0].GetString(), Is.EqualTo(message.ToEmail));
            Assert.That(handler.Payload.GetProperty("subject").GetString(), Is.EqualTo(message.Subject));
            Assert.That(handler.Payload.GetProperty("html").GetString(), Is.EqualTo(message.HtmlBody));
            Assert.That(handler.Payload.TryGetProperty("attachments", out _), Is.False);
        });
    }

    [Test]
    public async Task KeepsAllBudgetPdfAttachments()
    {
        using var handler = new RecordingHandler();
        using var client = Client(handler);
        var sender = Sender(client);

        await sender.SendAsync(new EmailDeliveryMessage("user@example.test", "Test user", "Budget", "<p>Report</p>",
            [new("budget.pdf", "application/pdf", [1, 2, 3]), new("summary.pdf", "application/pdf", [4, 5])]));

        var attachments = handler.Payload.GetProperty("attachments");
        Assert.Multiple(() =>
        {
            Assert.That(attachments.GetArrayLength(), Is.EqualTo(2));
            Assert.That(attachments[0].GetProperty("filename").GetString(), Is.EqualTo("budget.pdf"));
            Assert.That(attachments[0].GetProperty("content_type").GetString(), Is.EqualTo("application/pdf"));
            Assert.That(attachments[0].GetProperty("content").GetString(), Is.EqualTo("AQID"));
            Assert.That(attachments[1].GetProperty("content").GetString(), Is.EqualTo("BAU="));
        });
    }

    [Test]
    public void PropagatesProviderFailureWithoutExposingResponseBody()
    {
        using var handler = new RecordingHandler(HttpStatusCode.Forbidden);
        using var client = Client(handler);
        var error = Assert.ThrowsAsync<HttpRequestException>(() =>
            Sender(client).SendAsync(new EmailDeliveryMessage("user@example.test", "Test", "Subject", "Private content", [])));
        Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(error.Message, Is.EqualTo("Resend rejected the email (HTTP 403)."));
    }

    [Test]
    public async Task ResendWorkerUsesTheExistingQueueAndReportsRetries()
    {
        var consumer = new CapturingQueueConsumer();
        var audit = new CapturingAuditWriter();
        using var handler = new RecordingHandler(HttpStatusCode.TooManyRequests);
        using var host = new HostBuilder().ConfigureServices(services =>
        {
            services.AddEmailDelivery(Config("Resend"), processQueue: true);
            services.AddSingleton<IMessageQueueConsumer>(consumer);
            services.AddSingleton<IAuditEventWriter>(audit);
            services.AddHttpClient<ResendEmailTransport>()
                .ConfigurePrimaryHttpMessageHandler(() => handler);
        }).Build();

        await host.StartAsync();
        try
        {
            var deliver = await consumer.Delivery.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.That(consumer.QueueName, Is.EqualTo("test-email-queue"));
            Assert.That(consumer.RetryOptions!.MaxRetries, Is.EqualTo(3));
            var message = new EmailMessage("user@example.test", "Test", "Subject", "Body");
            Assert.ThrowsAsync<HttpRequestException>(() =>
                deliver(message, new QueueMessageContext("message", 1, 3), CancellationToken.None));
            Assert.That(audit.Events.Select(e => e.EventName), Is.EqualTo(new[]
            {
                "notification.delivery.attempted", "notification.delivery.failed", "notification.delivery.retry-scheduled"
            }));
            Assert.That(audit.Events.Select(e => e.CorrelationId), Is.All.EqualTo(message.NotificationId.ToString("D")));
        }
        finally
        {
            await host.StopAsync();
        }
        Assert.That(consumer.Disposed, Is.True);
    }

    [Test]
    public async Task AThirdProviderHandlesTheExistingWorkerAndBudgetSenderThroughRegistrationAlone()
    {
        var config = Config("Example", key: string.Empty);
        var consumer = new CapturingQueueConsumer();
        var transport = new CapturingEmailTransport();
        var configured = 0;
        using var host = new HostBuilder().ConfigureServices(services =>
        {
            services.AddSingleton(transport);
            services.AddEmailTransport<CapturingEmailTransport>(config, "example", (_, _) => configured++);
            services.AddEmailDelivery(config, processQueue: true);
            services.AddSingleton<IMessageQueueConsumer>(consumer);
        }).Build();

        await host.StartAsync();
        try
        {
            var deliver = await consumer.Delivery.Task.WaitAsync(TimeSpan.FromSeconds(5));
            var notification = new EmailMessage("user@example.test", "Test", "Verification", "Sample code");
            await deliver(notification, new QueueMessageContext("otp", 1, 3), CancellationToken.None);

            using var scope = host.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IBudgetDocumentEmailSender>().SendAsync(
                "user@example.test", "Test", "Budget", "Report", [new("budget.pdf", "application/pdf", [1, 2, 3])]);

            Assert.That(configured, Is.EqualTo(1));
            Assert.That(transport.Messages, Has.Count.EqualTo(2));
            Assert.That(transport.Messages[0].NotificationId, Is.EqualTo(notification.NotificationId));
            Assert.That(transport.Messages[0].HtmlBody, Is.EqualTo("Sample code"));
            Assert.That(transport.Messages[1].Attachments.Single().FileName, Is.EqualTo("budget.pdf"));
            Assert.That(transport.Messages[1].Attachments.Single().Content, Is.EqualTo(new byte[] { 1, 2, 3 }));
        }
        finally
        {
            await host.StopAsync();
        }
    }

    private sealed class CapturingEmailTransport : IEmailTransport
    {
        public string DeliveryMethod => "example";
        public List<EmailDeliveryMessage> Messages { get; } = [];

        public Task SendAsync(EmailDeliveryMessage message, CancellationToken ct = default)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }
    }

    private sealed class CapturingAuditWriter : IAuditEventWriter
    {
        public List<AuditEvent> Events { get; } = [];
        public Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default)
        {
            Events.Add(auditEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class CapturingQueueConsumer : IMessageQueueConsumer, IAsyncDisposable
    {
        public TaskCompletionSource<Func<EmailMessage, QueueMessageContext, CancellationToken, Task>> Delivery { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        public string? QueueName { get; private set; }
        public QueueRetryOptions? RetryOptions { get; private set; }
        public bool Disposed { get; private set; }

        public Task<IAsyncDisposable> ConsumeAsync<TMessage>(string queueName, Func<TMessage, CancellationToken, Task> handler,
            QueueRetryOptions retryOptions, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IAsyncDisposable> ConsumeAsync<TMessage>(string queueName,
            Func<TMessage, QueueMessageContext, CancellationToken, Task> handler,
            QueueRetryOptions retryOptions, CancellationToken cancellationToken = default)
        {
            QueueName = queueName;
            RetryOptions = retryOptions;
            Delivery.SetResult((message, context, ct) => handler((TMessage)(object)message, context, ct));
            return Task.FromResult<IAsyncDisposable>(this);
        }

        public ValueTask DisposeAsync()
        {
            Disposed = true;
            return ValueTask.CompletedTask;
        }
    }

    private static IConfiguration Config(string? provider, string key = "test-key")
    {
        var values = new Dictionary<string, string?>
        {
            ["Email:FromAddress"] = "sender@example.test",
            ["Email:FromName"] = "ZakaInsights",
            ["Email:ResendApiKey"] = key,
            ["EmailQueue:QueueName"] = "test-email-queue",
            ["EmailQueue:MaxRetries"] = "3",
            ["EmailQueue:RetryDelaySeconds"] = "1",
            ["RabbitMq:HostName"] = "localhost",
            ["RabbitMq:Port"] = "5672",
            ["RabbitMq:UserName"] = "test",
            ["RabbitMq:Password"] = "test",
            ["RabbitMq:VirtualHost"] = "/",
            ["RabbitMq:ClientProvidedName"] = "test-only"
        };
        if (provider is not null)
            values["Email:Provider"] = provider;
        if (!string.Equals(provider, "Resend", StringComparison.OrdinalIgnoreCase))
        {
            values["Email:Smtp:Host"] = "smtp.gmail.com";
            values["Email:Smtp:Port"] = "587";
            values["Email:Smtp:Username"] = "sender@example.test";
            values["Email:Smtp:Password"] = "test-only";
        }
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static HttpClient Client(HttpMessageHandler handler) =>
        new(handler, disposeHandler: false) { BaseAddress = new Uri("https://api.resend.com/") };

    private static ResendEmailTransport Sender(HttpClient client) =>
        new(client, Microsoft.Extensions.Options.Options.Create(new EmailDeliveryOptions
        {
            FromAddress = "sender@example.test", FromName = "ZakaInsights"
        }), Microsoft.Extensions.Options.Options.Create(new ResendEmailOptions { ResendApiKey = "test-key" }));

    private sealed class RecordingHandler(HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public Uri? Uri { get; private set; }
        public string? Authorization { get; private set; }
        public List<string> IdempotencyKeys { get; } = [];
        public JsonElement Payload { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Uri = request.RequestUri;
            Authorization = request.Headers.Authorization?.ToString();
            if (request.Headers.TryGetValues("Idempotency-Key", out var values))
                IdempotencyKeys.Add(values.Single());
            using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            Payload = json.RootElement.Clone();
            return new HttpResponseMessage(status)
            {
                Content = new StringContent("{\"message\":\"Private provider response\"}")
            };
        }
    }
}
