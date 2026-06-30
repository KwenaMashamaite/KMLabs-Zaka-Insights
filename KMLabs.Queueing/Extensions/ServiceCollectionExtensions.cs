using KMLabs.Queueing.Interfaces;
using KMLabs.Queueing.Options;
using KMLabs.Queueing.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KMLabs.Queueing.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddQueueing(this IServiceCollection services, IConfiguration configuration)
        {
            services
                .AddOptions<RabbitMqConnectionOptions>()
                .Bind(configuration.GetSection(RabbitMqConnectionOptions.SectionName))
                .Validate(options => !string.IsNullOrWhiteSpace(options.HostName), "RabbitMq:HostName is required.")
                .Validate(options => options.Port > 0, "RabbitMq:Port must be greater than zero.")
                .Validate(options => !string.IsNullOrWhiteSpace(options.UserName), "RabbitMq:UserName is required.")
                .Validate(options => !string.IsNullOrWhiteSpace(options.Password), "RabbitMq:Password is required.")
                .Validate(options => !string.IsNullOrWhiteSpace(options.VirtualHost), "RabbitMq:VirtualHost is required.")
                .Validate(options => !string.IsNullOrWhiteSpace(options.ClientProvidedName), "RabbitMq:ClientProvidedName is required.")
                .ValidateOnStart();

            services.AddSingleton<RabbitMqMessageQueue>();
            services.AddSingleton<IMessageQueuePublisher>(provider => provider.GetRequiredService<RabbitMqMessageQueue>());
            services.AddSingleton<IMessageQueueConsumer>(provider => provider.GetRequiredService<RabbitMqMessageQueue>());

            return services;
        }
    }
}
