using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Application.Templates.Emails;

/// <summary>
/// Defines the budget finalization confirmation email template.
/// </summary>
public partial class BudgetFinalized
{
    /// <summary>
    /// Gets or sets the recipient's display name.
    /// </summary>
    [Parameter]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the first date covered by the finalized budget.
    /// </summary>
    [Parameter]
    public DateTime PeriodStart { get; set; }

    /// <summary>
    /// Gets or sets the final date covered by the finalized budget.
    /// </summary>
    [Parameter]
    public DateTime PeriodEnd { get; set; }
}
