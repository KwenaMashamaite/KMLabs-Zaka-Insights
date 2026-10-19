using KMLabs.Schedulling.Extensions;
using KMLabs.Schedulling.Models;
using KMLabs.ZakaInsights.Api.Options;
using KMLabs.ZakaInsights.Application.Extensions;
using KMLabs.ZakaInsights.Application.Jobs;
using KMLabs.ZakaInsights.DTOs.Features;

namespace KMLabs.ZakaInsights.Api.Extensions
{
    public static class BudgetCreationJobServiceCollectionExtensions
    {
        public static IServiceCollection AddBudgetCreationJob(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            if (!configuration.GetRequiredFeatureState(FeatureNames.BudgetCreationJob))
            {
                return services;
            }

            var section = configuration.GetRequiredSection(BudgetCreationJobOptions.SectionName);
            services
                .AddOptions<BudgetCreationJobOptions>()
                .Bind(section)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            var jobOptions = section.Get<BudgetCreationJobOptions>()
                ?? throw new InvalidOperationException($"{BudgetCreationJobOptions.SectionName} configuration is required.");

            services.AddSchedulling();
            services.AddScheduledJob<BudgetCreationJob>(options =>
            {
                options.JobName = "Budget creation";
                options.Frequency = ScheduleFrequency.Daily;
                options.TimeOfDay = jobOptions.RunAt!.Value;
                options.ConditionalRetry.Enabled = true;
                options.ConditionalRetry.RetryInterval = TimeSpan.FromHours(jobOptions.RetryIntervalHours);
                options.ConditionalRetry.RetryFor = TimeSpan.FromDays(jobOptions.RetryForDays);
            });

            return services;
        }
    }
}
