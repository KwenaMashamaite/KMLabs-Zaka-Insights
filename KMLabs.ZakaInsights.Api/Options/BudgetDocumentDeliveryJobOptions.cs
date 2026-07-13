using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.Api.Options
{
    /// <summary>
    /// Configures monthly budget document delivery.
    /// </summary>
    public sealed class BudgetDocumentDeliveryJobOptions
    {
        /// <summary>Gets the configuration section that contains budget report delivery defaults.</summary>
        public const string SectionName = "BudgetDocumentDeliveryJob";

        /// <summary>Gets or sets the default recurring calendar day.</summary>
        [Range(1, 31)]
        public int DayOfMonth { get; set; }

        /// <summary>Gets or sets the default local delivery time.</summary>
        [Required]
        public TimeOnly? RunAt { get; set; }

        /// <summary>Gets or sets the time zone used for default and user-specific schedules.</summary>
        [Required]
        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>Gets or sets how often due user-specific delivery schedules are checked.</summary>
        public TimeSpan CheckEvery { get; set; } = TimeSpan.FromMinutes(5);
    }
}
