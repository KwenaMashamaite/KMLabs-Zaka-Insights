using KMLabs.Queueing.Interfaces;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models.Budgets;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

[TestFixture]
internal sealed class BudgetFinalizationWorkerTests
{
    private const string UserId = "budget-owner";

    private IBudgetDocumentDeliveryService _deliveryService = null!;
    private IUserExecutionContext _userExecutionContext = null!;
    private ServiceProvider _serviceProvider = null!;
    private BudgetFinalizationWorker _worker = null!;

    [SetUp]
    public void SetUp()
    {
        _deliveryService = Substitute.For<IBudgetDocumentDeliveryService>();
        _userExecutionContext = Substitute.For<IUserExecutionContext>();
        _userExecutionContext.BeginScope(Arg.Any<string>())
            .Returns(Substitute.For<IDisposable>());

        var services = new ServiceCollection();
        services.AddScoped<IUserExecutionContext>(_ => _userExecutionContext);
        services.AddScoped<IBudgetDocumentDeliveryService>(_ => _deliveryService);
        services.AddScoped<IBudgetFinalizationNotificationService>(
            _ => Substitute.For<IBudgetFinalizationNotificationService>());
        _serviceProvider = services.BuildServiceProvider();
        _worker = new BudgetFinalizationWorker(
            Substitute.For<IMessageQueueConsumer>(),
            _serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            Microsoft.Extensions.Options.Options.Create(new BudgetFinalizationQueueOptions
            {
                QueueName = "budget-finalization",
                MaxRetries = 3,
                RetryDelaySeconds = 1
            }),
            NullLogger<BudgetFinalizationWorker>.Instance);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _serviceProvider.DisposeAsync();
    }

    [Test]
    public async Task ProcessAsync_RequestedDocumentDelivery_DeliversSelectedDocumentForOwner()
    {
        var workItem = new BudgetFinalizationWorkItem(
            UserId,
            0,
            BudgetFinalizationWorkType.RequestedDocumentDelivery,
            "budget-57");

        await _worker.ProcessAsync(workItem, CancellationToken.None);

        _userExecutionContext.Received(1).BeginScope(UserId);
        await _deliveryService.Received(1).DeliverAsync(
            "budget-57",
            CancellationToken.None);
        await _deliveryService.DidNotReceive().DeliverInterimAsync(
            Arg.Any<int>(),
            Arg.Any<DateTime>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ProcessAsync_InterimDocumentDelivery_PreservesBudgetAndReportingDate()
    {
        var reportThrough = new DateTime(2026, 10, 18);
        var workItem = new BudgetFinalizationWorkItem(
            UserId,
            57,
            BudgetFinalizationWorkType.InterimDocumentDelivery,
            ReportThrough: reportThrough);

        await _worker.ProcessAsync(workItem, CancellationToken.None);

        _userExecutionContext.Received(1).BeginScope(UserId);
        await _deliveryService.Received(1).DeliverInterimAsync(
            57,
            reportThrough,
            CancellationToken.None);
        await _deliveryService.DidNotReceive().DeliverAsync(
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public void ProcessAsync_RequestedDocumentWithoutIdentifier_RejectsMessageWithoutDelivery()
    {
        var workItem = new BudgetFinalizationWorkItem(
            UserId,
            0,
            BudgetFinalizationWorkType.RequestedDocumentDelivery);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _worker.ProcessAsync(workItem, CancellationToken.None));

        Assert.That(
            exception!.Message,
            Is.EqualTo("A document identifier is required for requested document delivery."));
        Assert.That(_deliveryService.ReceivedCalls(), Is.Empty);
    }
}
