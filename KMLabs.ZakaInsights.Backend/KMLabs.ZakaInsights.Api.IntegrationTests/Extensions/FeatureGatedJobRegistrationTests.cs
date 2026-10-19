using KMLabs.ZakaInsights.Api.Extensions;
using KMLabs.ZakaInsights.Application.Jobs;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DTOs.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Extensions;

[TestFixture]
internal sealed class FeatureGatedJobRegistrationTests
{
    [TestCase(true)]
    [TestCase(false)]
    public void AddBudgetCreationJob_FeatureState_ControlsJobRegistration(bool enabled)
    {
        var services = new ServiceCollection();
        var configuration = CreateConfiguration(
            FeatureNames.BudgetCreationJob,
            enabled,
            new Dictionary<string, string?>
            {
                ["BudgetCreationJob:RunAt"] = "02:00:00",
                ["BudgetCreationJob:RetryIntervalHours"] = "24",
                ["BudgetCreationJob:RetryForDays"] = "31"
            });

        services.AddBudgetCreationJob(configuration);

        Assert.That(
            services.Any(descriptor => descriptor.ServiceType == typeof(BudgetCreationJob)),
            Is.EqualTo(enabled));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void AddBudgetDocumentDeliveryJob_FeatureState_ControlsJobRegistration(bool enabled)
    {
        var services = new ServiceCollection();
        var configuration = CreateConfiguration(
            FeatureNames.BudgetDocumentDeliveryJob,
            enabled,
            new Dictionary<string, string?>
            {
                ["BudgetDocumentDeliveryJob:DayOfMonth"] = "28",
                ["BudgetDocumentDeliveryJob:RunAt"] = "18:00:00",
                ["BudgetDocumentDeliveryJob:TimeZoneId"] = "South Africa Standard Time",
                ["BudgetDocumentDeliveryJob:CheckEvery"] = "00:05:00"
            });

        services.AddBudgetDocumentDeliveryJob(configuration);

        Assert.Multiple(() =>
        {
            Assert.That(
                services.Any(descriptor =>
                    descriptor.ServiceType == typeof(BudgetDocumentDeliveryJob)),
                Is.EqualTo(enabled));
            Assert.That(
                services.Any(descriptor =>
                    descriptor.ServiceType == typeof(BudgetDocumentDeliveryDefaults)),
                Is.True);
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public void AddPaySlipUploadReminderJob_FeatureState_ControlsJobRegistration(bool enabled)
    {
        var services = new ServiceCollection();
        var configuration = CreateConfiguration(
            FeatureNames.PaySlipUploadReminderJob,
            enabled,
            new Dictionary<string, string?>
            {
                ["PaySlipUploadReminderJob:DefaultDayOfMonth"] = "3",
                ["PaySlipUploadReminderJob:DefaultRunAt"] = "18:00:00",
                ["PaySlipUploadReminderJob:DefaultFrequencyDays"] = "1",
                ["PaySlipUploadReminderJob:DefaultMaxTimes"] = "3",
                ["PaySlipUploadReminderJob:TimeZoneId"] = "South Africa Standard Time",
                ["PaySlipUploadReminderJob:CheckEvery"] = "00:05:00"
            });

        services.AddPaySlipUploadReminderJob(configuration);

        Assert.Multiple(() =>
        {
            Assert.That(
                services.Any(descriptor =>
                    descriptor.ServiceType == typeof(PaySlipUploadReminderJob)),
                Is.EqualTo(enabled));
            Assert.That(
                services.Any(descriptor =>
                    descriptor.ServiceType == typeof(PaySlipUploadReminderDefaults)),
                Is.True);
        });
    }

    private static IConfiguration CreateConfiguration(
        string featureName,
        bool enabled,
        IReadOnlyDictionary<string, string?> values)
    {
        var configurationValues = new Dictionary<string, string?>(values, StringComparer.Ordinal)
        {
            [$"FeatureManagement:{featureName}"] = enabled.ToString()
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(configurationValues)
            .Build();
    }
}
