using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Application.Templates.Emails
{
    /// <summary>
    /// Renders a payslip and budget setup reminder email.
    /// </summary>
    public partial class PaySlipUploadReminder
    {
        /// <summary>Gets or sets the recipient's display name.</summary>
        [Parameter]
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the payslip month needed for the budget period.</summary>
        [Parameter]
        public DateTime PaySlipMonth { get; set; }

        /// <summary>Gets or sets the budget month being set up.</summary>
        [Parameter]
        public DateTime BudgetMonth { get; set; }

        /// <summary>Gets or sets the budget period start date.</summary>
        [Parameter]
        public DateTime PeriodStart { get; set; }

        /// <summary>Gets or sets the budget period end date.</summary>
        [Parameter]
        public DateTime PeriodEnd { get; set; }

        /// <summary>Gets or sets a value indicating whether the required payslip is already uploaded.</summary>
        [Parameter]
        public bool PaySlipUploaded { get; set; }
    }
}
