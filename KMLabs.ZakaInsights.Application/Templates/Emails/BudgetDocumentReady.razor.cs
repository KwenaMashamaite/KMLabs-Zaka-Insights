using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Application.Templates.Emails
{
    /// <summary>
    /// Defines the monthly budget document email template.
    /// </summary>
    public partial class BudgetDocumentReady
    {
        [Parameter]
        public string Name { get; set; } = string.Empty;

        [Parameter]
        public DateTime PeriodStart { get; set; }

        [Parameter]
        public DateTime PeriodEnd { get; set; }
    }
}
