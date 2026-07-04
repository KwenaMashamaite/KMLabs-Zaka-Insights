using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Application.Templates.Emails
{
    public partial class BudgetPeriodCreated
    {
        [Parameter]
        public string Name { get; set; } = string.Empty;

        [Parameter]
        public DateTime FromDate { get; set; }

        [Parameter]
        public DateTime ToDate { get; set; }

        [Parameter]
        public int BudgetCount { get; set; }
    }
}
