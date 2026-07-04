using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.Api.Options
{
    public sealed class BudgetCreationJobOptions
    {
        public const string SectionName = "BudgetCreationJob";

        [Range(1, 31)]
        public int StartDay { get; set; }

        [Required]
        public TimeOnly? RunAt { get; set; }

        [Range(1, int.MaxValue)]
        public int RetryIntervalHours { get; set; }

        [Range(1, int.MaxValue)]
        public int RetryForDays { get; set; }
    }
}
