using Microsoft.AspNetCore.Components;
using KMLabs.ZakaInsights.DTOs.Settings;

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
        /// Gets or sets the report types attached to the email.
        /// </summary>
        [Parameter]
        public BudgetDocumentDeliveryReportSelection ReportSelection { get; set; }

        private string ReportDescription => ReportSelection switch
        {
            BudgetDocumentDeliveryReportSelection.Advanced => "Advanced budget report",
            BudgetDocumentDeliveryReportSelection.Both => "Standard and Advanced budget reports",
            _ => "Standard budget report"
        };

        private string AttachmentVerb =>
            ReportSelection == BudgetDocumentDeliveryReportSelection.Both ? "are" : "is";
    }
}
