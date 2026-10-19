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
    /// Registers the dispatcher that evaluates user-specific payslip upload reminder schedules.
    /// </summary>
    public static class PaySlipUploadReminderJobServiceCollectionExtensions
    {
        /// <summary>
        /// Registers payslip reminder defaults and the recurring due-reminder dispatcher.
        /// </summary>
        /// <param name="services">The service collection to which reminder services are added.</param>
        /// <param name="configuration">The application configuration containing reminder defaults.</param>
        /// <returns>The supplied service collection.</returns>
        public static IServiceCollection AddPaySlipUploadReminderJob(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var section = configuration.GetRequiredSection(PaySlipUploadReminderJobOptions.SectionName);
            services
                .AddOptions<PaySlipUploadReminderJobOptions>()
                .Bind(section)
                .ValidateDataAnnotations()
                .Validate(options => options.CheckEvery > TimeSpan.Zero, "CheckEvery must be greater than zero.")
                .ValidateOnStart();
            var jobOptions = section.Get<PaySlipUploadReminderJobOptions>()
                ?? throw new InvalidOperationException($"{PaySlipUploadReminderJobOptions.SectionName} configuration is required.");
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(jobOptions.TimeZoneId);
            services.AddSingleton(new PaySlipUploadReminderDefaults(
                jobOptions.DefaultDayOfMonth,
                jobOptions.DefaultRunAt!.Value,
                jobOptions.DefaultFrequencyDays,
                jobOptions.DefaultMaxTimes,
                timeZone));

            if (!configuration.GetRequiredFeatureState(FeatureNames.PaySlipUploadReminderJob))
            {
                return services;
            }

            services.AddSchedulling();
            services.AddScheduledJob<PaySlipUploadReminderJob>(options =>
            {
                options.JobName = "Payslip upload reminders";
                options.Frequency = ScheduleFrequency.Interval;
                options.Interval = jobOptions.CheckEvery;
                options.TimeZone = timeZone;
                options.RunImmediately = true;
            });

            return services;
        }
    }
}
