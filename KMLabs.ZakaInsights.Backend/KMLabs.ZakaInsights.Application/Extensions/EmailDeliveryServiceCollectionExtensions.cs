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

namespace KMLabs.ZakaInsights.Application.Extensions;

/// <summary>Composes email transports separately from email publishing and delivery.</summary>
public static class EmailDeliveryServiceCollectionExtensions
{
    /// <summary>Registers a transport and, if selected, its provider-specific configuration.</summary>
    public static IServiceCollection AddEmailTransport<TTransport>(
        this IServiceCollection services,
        IConfiguration configuration,
        string provider,
        Action<IServiceCollection, IConfigurationSection>? configure = null)
        where TTransport : class, IEmailTransport
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        var key = ProviderKey(provider);
        if (services.Any(descriptor => descriptor.ServiceType == typeof(IEmailTransport) &&
            Equals(descriptor.ServiceKey, key)))
            throw new InvalidOperationException($"An email transport is already registered for {provider}.");

        var section = configuration.GetSection(EmailDeliveryOptions.SectionName);
        if (key == SelectedProviderKey(section))
            configure?.Invoke(services, section);

        services.TryAddScoped<TTransport>();
        services.AddKeyedScoped<IEmailTransport>(key, (sp, _) => sp.GetRequiredService<TTransport>());
        return services;
    }

    /// <summary>Registers one publisher, one optional worker, and the configured transport.</summary>
    public static IServiceCollection AddEmailDelivery(
        this IServiceCollection services, IConfiguration configuration, bool processQueue)
    {
        var section = configuration.GetSection(EmailDeliveryOptions.SectionName);
        var key = SelectedProviderKey(section);

        services.AddEmailTransport<GmailEmailTransport>(configuration, EmailDeliveryOptions.Gmail, (sp, email) =>
        {
            sp.AddOptions<SmtpEmailOptions>().Bind(email.GetSection("Smtp"))
                .Validate(o => !string.IsNullOrWhiteSpace(o.Host), "Email:Smtp:Host is required.")
                .Validate(o => o.Port > 0, "Email:Smtp:Port must be greater than zero.")
                .Validate(o => !string.IsNullOrWhiteSpace(o.Username), "Email:Smtp:Username is required.")
                .Validate(o => !string.IsNullOrWhiteSpace(o.Password), "Email:Smtp:Password is required.")
                .ValidateOnStart();
        });
        services.AddEmailTransport<ResendEmailTransport>(configuration, EmailDeliveryOptions.Resend, (sp, email) =>
        {
            sp.AddOptions<ResendEmailOptions>().Bind(email)
                .Validate(o => !string.IsNullOrWhiteSpace(o.ResendApiKey),
                    "Email:ResendApiKey is required when Resend is selected.")
                .ValidateOnStart();
            sp.AddHttpClient<ResendEmailTransport>(client =>
            {
                client.BaseAddress = new Uri("https://api.resend.com/");
                client.Timeout = TimeSpan.FromSeconds(30);
            });
        });

        if (!services.Any(descriptor => descriptor.ServiceType == typeof(IEmailTransport) &&
            Equals(descriptor.ServiceKey, key)))
            throw new InvalidOperationException("Email:Provider must name a registered email transport.");

        services.AddOptions<EmailDeliveryOptions>().Bind(section)
            .Validate(o => !string.IsNullOrWhiteSpace(o.FromAddress), "Email:FromAddress is required.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.FromName), "Email:FromName is required.")
            .ValidateOnStart();
        services.AddScoped<IEmailTransport>(sp => sp.GetRequiredKeyedService<IEmailTransport>(key));

        // Preserve the shared package's queue producer, message contract and options.
        services.AddOptions<EmailQueueOptions>()
            .Bind(configuration.GetSection(EmailQueueOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.QueueName), "EmailQueue:QueueName is required.")
            .Validate(o => o.MaxRetries >= 0, "EmailQueue:MaxRetries must be zero or greater.")
            .Validate(o => o.RetryDelaySeconds > 0, "EmailQueue:RetryDelaySeconds must be greater than zero.")
            .ValidateOnStart();

        services.AddQueueing(configuration);
        services.AddScoped<IEmailSender, QueuedEmailSender>();
        services.AddScoped<IBudgetDocumentEmailSender, BudgetDocumentEmailSender>();
        if (processQueue)
            services.AddHostedService<EmailDeliveryWorker>();

        return services;
    }

    private static string SelectedProviderKey(IConfigurationSection email) =>
        ProviderKey(email[nameof(EmailDeliveryOptions.Provider)] ?? EmailDeliveryOptions.Gmail);

    private static string ProviderKey(string provider) => provider.Trim().ToUpperInvariant();
}
