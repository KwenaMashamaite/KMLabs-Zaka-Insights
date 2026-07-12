using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.Api.Options
{
    /// <summary>
    /// Configures monthly budget document delivery.
    /// </summary>
    public sealed class BudgetDocumentDeliveryJobOptions
    {
        public const string SectionName = "BudgetDocumentDeliveryJob";

        [Range(1, 28)]
        public int DayOfMonth { get; set; }

        [Required]
        public TimeOnly? RunAt { get; set; }

        [Required]
        public string TimeZoneId { get; set; } = string.Empty;
    }
}
