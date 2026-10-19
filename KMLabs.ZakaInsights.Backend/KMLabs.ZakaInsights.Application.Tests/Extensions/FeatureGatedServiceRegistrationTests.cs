using KMLabs.Notifications.Services;
using KMLabs.ZakaInsights.Application.Extensions;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DTOs.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace KMLabs.ZakaInsights.Application.Tests.Extensions;

[TestFixture]
internal sealed class FeatureGatedServiceRegistrationTests
{
    [TestCase(true, true)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(false, false)]
    public void AddApplication_QueueFeatureStates_ControlHostedConsumers(
        bool emailQueueEnabled,
        bool budgetQueueEnabled)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication(CreateConfiguration(emailQueueEnabled, budgetQueueEnabled));

        var hostedServiceTypes = services
            .Where(descriptor => descriptor.ServiceType == typeof(IHostedService))
            .Select(descriptor => descriptor.ImplementationType)
            .Where(type => type != null)
            .ToList();

        Assert.Multiple(() =>
        {
            Assert.That(
                hostedServiceTypes.Contains(typeof(QueuedEmailDeliveryHostedService)),
                Is.EqualTo(emailQueueEnabled));
            Assert.That(
                hostedServiceTypes.Contains(typeof(BudgetFinalizationWorker)),
                Is.EqualTo(budgetQueueEnabled));
        });
    }

    private static IConfiguration CreateConfiguration(
        bool emailQueueEnabled,
        bool budgetQueueEnabled)
    {
        var values = FeatureNames.All.ToDictionary(
            featureName => $"FeatureManagement:{featureName}",
            _ => (string?)bool.TrueString,
            StringComparer.Ordinal);
        values["ConnectionStrings:DefaultConnection"] =
            "Host=localhost;Database=test;Username=test;Password=test";
        values["DataProtection:KeyPath"] = Path.GetTempPath();
        values["BudgetFinalizationQueue:QueueName"] = "budget-finalization";
        values["BudgetFinalizationQueue:MaxRetries"] = "3";
        values["BudgetFinalizationQueue:RetryDelaySeconds"] = "1";
        values["Email:FromAddress"] = "no-reply@example.com";
        values["Email:FromName"] = "ZakaInsights";
        values["Email:Smtp:Host"] = "localhost";
        values["Email:Smtp:Port"] = "25";
        values["Email:Smtp:EnableSsl"] = "false";
        values["Email:Smtp:Username"] = "test";
        values["Email:Smtp:Password"] = "test";
        values["EmailQueue:QueueName"] = "email";
        values["EmailQueue:MaxRetries"] = "3";
        values["EmailQueue:RetryDelaySeconds"] = "1";
        values["RabbitMq:HostName"] = "localhost";
        values["RabbitMq:Port"] = "5672";
        values["RabbitMq:UserName"] = "guest";
        values["RabbitMq:Password"] = "guest";
        values["RabbitMq:VirtualHost"] = "/";
        values["RabbitMq:ClientProvidedName"] = "tests";
        values[$"FeatureManagement:{FeatureNames.EmailQueueProcessing}"] =
            emailQueueEnabled.ToString();
        values[$"FeatureManagement:{FeatureNames.BudgetBackgroundQueueProcessing}"] =
            budgetQueueEnabled.ToString();

        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }
}
