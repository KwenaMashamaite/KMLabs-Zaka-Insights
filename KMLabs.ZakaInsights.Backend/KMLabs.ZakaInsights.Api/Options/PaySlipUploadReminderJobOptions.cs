using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.Api.Options
{
    /// <summary>
    /// Configures payslip and budget setup reminder dispatching.
    /// </summary>
    public sealed class PaySlipUploadReminderJobOptions
    {
        /// <summary>Gets the configuration section that contains reminder defaults.</summary>
        public const string SectionName = "PaySlipUploadReminderJob";

        /// <summary>Gets or sets the default reminder calendar day.</summary>
        [Range(1, 31)]
        public int DefaultDayOfMonth { get; set; }

        /// <summary>Gets or sets the default local reminder time.</summary>
        [Required]
        public TimeOnly? DefaultRunAt { get; set; }

        /// <summary>Gets or sets the default number of days between reminder attempts.</summary>
        [Range(1, int.MaxValue)]
        public int DefaultFrequencyDays { get; set; }

        /// <summary>Gets or sets the default maximum reminder attempts per missing budget period.</summary>
        [Range(1, int.MaxValue)]
        public int DefaultMaxTimes { get; set; }

        /// <summary>Gets or sets the time zone used to evaluate reminder schedules.</summary>
        [Required]
        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>Gets or sets how often due reminders are checked.</summary>
        public TimeSpan CheckEvery { get; set; }
    }
}
