using KMLabs.Queueing.Extensions;
using KMLabs.Notifications.Interfaces;
using KMLabs.Notifications.Options;
using KMLabs.Notifications.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KMLabs.Notifications.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddNotifications(this IServiceCollection services, IConfiguration configuration)
        {
            services
                .AddOptions<EmailOptions>()
                .Bind(configuration.GetSection(EmailOptions.SectionName))
                .Validate(options => !string.IsNullOrWhiteSpace(options.FromAddress), "Email:FromAddress is required.")
                .Validate(options => !string.IsNullOrWhiteSpace(options.FromName), "Email:FromName is required.")
                .Validate(options => options.Smtp != null, "Email:Smtp is required.")
                .Validate(options => !string.IsNullOrWhiteSpace(options.Smtp?.Host), "Email:Smtp:Host is required.")
                .Validate(options => options.Smtp?.Port > 0, "Email:Smtp:Port must be greater than zero.")
                .Validate(options => !string.IsNullOrWhiteSpace(options.Smtp?.Username), "Email:Smtp:Username is required.")
                .Validate(options => !string.IsNullOrWhiteSpace(options.Smtp?.Password), "Email:Smtp:Password is required.")
                .ValidateOnStart();

            services
                .AddOptions<EmailQueueOptions>()
                .Bind(configuration.GetSection(EmailQueueOptions.SectionName))
                .Validate(options => !string.IsNullOrWhiteSpace(options.QueueName), "EmailQueue:QueueName is required.")
                .Validate(options => options.MaxRetries >= 0, "EmailQueue:MaxRetries must be zero or greater.")
                .Validate(options => options.RetryDelaySeconds > 0, "EmailQueue:RetryDelaySeconds must be greater than zero.")
                .ValidateOnStart();

            services.AddQueueing(configuration);

            services.AddScoped<SmtpEmailSender>();
            services.AddScoped<IEmailSender, QueuedEmailSender>();
            services.AddHostedService<QueuedEmailDeliveryHostedService>();

            return services;
        }
    }
}
