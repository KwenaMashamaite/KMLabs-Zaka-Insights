using KMLabs.Schedulling.Extensions;
using KMLabs.Schedulling.Models;
using KMLabs.ZakaInsights.Api.Options;
using KMLabs.ZakaInsights.Application.Jobs;

namespace KMLabs.ZakaInsights.Api.Extensions
{
    /// <summary>
    /// Registers monthly budget document delivery.
    /// </summary>
    public static class BudgetDocumentDeliveryJobServiceCollectionExtensions
    {
        public static IServiceCollection AddBudgetDocumentDeliveryJob(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var section = configuration.GetRequiredSection(BudgetDocumentDeliveryJobOptions.SectionName);
            services
                .AddOptions<BudgetDocumentDeliveryJobOptions>()
                .Bind(section)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            var jobOptions = section.Get<BudgetDocumentDeliveryJobOptions>()
                ?? throw new InvalidOperationException($"{BudgetDocumentDeliveryJobOptions.SectionName} configuration is required.");
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(jobOptions.TimeZoneId);

            services.AddSchedulling();
            services.AddScheduledJob<BudgetDocumentDeliveryJob>(options =>
            {
                options.JobName = "Budget document delivery";
                options.Frequency = ScheduleFrequency.Monthly;
                options.DaysOfMonth = [jobOptions.DayOfMonth];
                options.TimeOfDay = jobOptions.RunAt!.Value;
                options.TimeZone = timeZone;
            });

            return services;
        }
    }
}
