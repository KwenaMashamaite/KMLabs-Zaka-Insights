using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Application.Templates.Emails
{
    /// <summary>
    /// Defines the monthly budget document email template.
    /// </summary>
    public partial class BudgetDocumentReady
    {
        /// <summary>
        /// Gets or sets the recipient's display name.
        /// </summary>
        [Parameter]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first date covered by the attached report.
        /// </summary>
        [Parameter]
        public DateTime PeriodStart { get; set; }

        /// <summary>
        /// Gets or sets the final date covered by the attached report.
        /// </summary>
        [Parameter]
        public DateTime PeriodEnd { get; set; }

        /// <summary>
        /// Gets or sets whether the attachment reports progress for an incomplete budget period.
        /// </summary>
        [Parameter]
        public bool IsInterim { get; set; }

    }
}
