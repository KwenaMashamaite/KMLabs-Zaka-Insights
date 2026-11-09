using KMLabs.Schedulling.Extensions;
using KMLabs.Schedulling.Models;
using KMLabs.ZakaInsights.Api.Options;
using KMLabs.ZakaInsights.Application.Extensions;
using KMLabs.ZakaInsights.Application.Jobs;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DTOs.Features;

namespace KMLabs.ZakaInsights.Api.Extensions
{
    /// <summary>
    /// Registers the dispatcher that evaluates configured and user-specific budget report delivery schedules.
    /// </summary>
    public static class BudgetDocumentDeliveryJobServiceCollectionExtensions
    {
        /// <summary>
        /// Registers budget report delivery defaults and the recurring due-delivery dispatcher.
        /// </summary>
        /// <param name="services">The service collection to which delivery services are added.</param>
        /// <param name="configuration">The application configuration containing delivery defaults.</param>
        /// <returns>The supplied service collection.</returns>
        public static IServiceCollection AddBudgetDocumentDeliveryJob(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var section = configuration.GetRequiredSection(BudgetDocumentDeliveryJobOptions.SectionName);
            services
                .AddOptions<BudgetDocumentDeliveryJobOptions>()
                .Bind(section)
                .ValidateDataAnnotations()
                .Validate(options => options.CheckEvery > TimeSpan.Zero, "CheckEvery must be greater than zero.")
                .ValidateOnStart();
            var jobOptions = section.Get<BudgetDocumentDeliveryJobOptions>()
                ?? throw new InvalidOperationException($"{BudgetDocumentDeliveryJobOptions.SectionName} configuration is required.");
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(jobOptions.TimeZoneId);
            services.AddSingleton(new BudgetDocumentDeliveryDefaults(
                jobOptions.DayOfMonth,
                jobOptions.RunAt!.Value,
                timeZone));

            if (!configuration.GetRequiredFeatureState(FeatureNames.BudgetDocumentDeliveryJob))
            {
                return services;
            }

            services.AddSchedulling();
            services.AddScheduledJob<BudgetDocumentDeliveryJob>(options =>
            {
                options.JobName = "Budget document delivery";
                options.Frequency = ScheduleFrequency.Interval;
                options.Interval = jobOptions.CheckEvery;
                options.TimeZone = timeZone;
                options.RunImmediately = true;
            });

            return services;
        }
    }
}
