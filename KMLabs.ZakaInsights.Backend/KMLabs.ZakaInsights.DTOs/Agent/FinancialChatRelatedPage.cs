using System.ComponentModel;

namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>
/// Identifies an application destination related to a financial answer.
/// </summary>
[Description("A safe application navigation action related to the answer.")]
public sealed class FinancialChatRelatedPage
{
    /// <summary>
    /// Gets the customer-facing action label.
    /// </summary>
    [Description("A short navigation label for the selected page, such as View transactions or Open budget. Do not describe an analysis action.")]
    public string Label { get; init; } = string.Empty;

    /// <summary>
    /// Gets the application page to open.
    /// </summary>
    [Description("The related application page.")]
    public FinancialChatPage Page { get; init; }

    /// <summary>
    /// Gets the exact imported transactions to display when opening the transactions page.
    /// </summary>
    [Description("For the transactions page, include every exact imported transaction used in the answer. Leave empty for other pages.")]
    public IReadOnlyList<FinancialChatTransactionReference> TransactionReferences { get; init; } = [];
}
