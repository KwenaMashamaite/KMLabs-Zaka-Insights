using KMLabs.Notifications.Extensions;
using KMLabs.Notifications.Interfaces;
using KMLabs.Notifications.Options;
using KMLabs.Notifications.Services;
using KMLabs.Queueing.Extensions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace KMLabs.ZakaInsights.Application.Extensions;

/// <summary>Registers the configured email transport without changing the producer or queue contract.</summary>
public static class EmailDeliveryServiceCollectionExtensions
{
    public static IServiceCollection AddEmailDelivery(
        this IServiceCollection services, IConfiguration configuration, bool processQueue)
    {
        var section = configuration.GetSection(EmailDeliveryOptions.SectionName);
        var provider = section[nameof(EmailDeliveryOptions.Provider)] ?? EmailDeliveryOptions.Gmail;
        if (string.Equals(provider, EmailDeliveryOptions.Gmail, StringComparison.OrdinalIgnoreCase))
        {
            services.AddNotifications(configuration);
            if (!processQueue)
            {
                var registration = services.FirstOrDefault(descriptor =>
                    descriptor.ServiceType == typeof(IHostedService) &&
                    descriptor.ImplementationType == typeof(QueuedEmailDeliveryHostedService));
                if (registration is not null)
                    services.Remove(registration);
            }

            services.AddScoped<IBudgetDocumentEmailSender, BudgetDocumentEmailSender>();
            return services;
        }

        if (!string.Equals(provider, EmailDeliveryOptions.Resend, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Email:Provider must be Gmail or Resend.");

        services.AddOptions<EmailDeliveryOptions>()
            .Bind(section)
            .Validate(options => !string.IsNullOrWhiteSpace(options.FromAddress), "Email:FromAddress is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.FromName), "Email:FromName is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.ResendApiKey),
                "Email:ResendApiKey is required when Resend is selected.")
            .ValidateOnStart();

        // Notifications 2.0 couples its worker and validation to SMTP. Keep its
        // publisher and message contract, and select a different delivery worker.
        services.AddOptions<EmailQueueOptions>()
            .Bind(configuration.GetSection(EmailQueueOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.QueueName), "EmailQueue:QueueName is required.")
            .Validate(options => options.MaxRetries >= 0, "EmailQueue:MaxRetries must be zero or greater.")
            .Validate(options => options.RetryDelaySeconds > 0, "EmailQueue:RetryDelaySeconds must be greater than zero.")
            .ValidateOnStart();

        services.AddQueueing(configuration);
        services.TryAddScoped<IEmailSender, QueuedEmailSender>();
        services.AddHttpClient<ResendEmailSender>(client =>
        {
            client.BaseAddress = new Uri("https://api.resend.com/");
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        services.AddScoped<IBudgetDocumentEmailSender>(provider => provider.GetRequiredService<ResendEmailSender>());
        if (processQueue)
            services.AddHostedService<ResendEmailDeliveryHostedService>();

        return services;
    }
}
