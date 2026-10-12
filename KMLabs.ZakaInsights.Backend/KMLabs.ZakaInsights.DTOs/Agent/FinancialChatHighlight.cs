using System.ComponentModel;

namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>
/// Represents a notable finding in a structured financial answer.
/// </summary>
[Description("A notable financial finding with a title, explanation, and semantic tone.")]
public sealed class FinancialChatHighlight
{
    /// <summary>
    /// Gets the concise finding title.
    /// </summary>
    [Description("A concise customer-facing title.")]
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Gets the explanation of why the finding matters.
    /// </summary>
    [Description("One short sentence explaining why the finding matters.")]
    public string Detail { get; init; } = string.Empty;

    /// <summary>
    /// Gets the semantic tone used to style the finding.
    /// </summary>
    [Description("The semantic tone of the finding.")]
    public FinancialChatTone Tone { get; init; } = FinancialChatTone.Neutral;
}
