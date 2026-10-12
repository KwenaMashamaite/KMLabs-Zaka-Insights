using System.ComponentModel;

namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>
/// Represents a prominent value in a structured financial answer.
/// </summary>
[Description("A prominent financial value with a short label and optional context.")]
public sealed class FinancialChatMetric
{
    /// <summary>
    /// Gets the formatted value, including its currency or percentage notation where applicable.
    /// </summary>
    [Description("The exact formatted value, for example R2,840.50, 12, or 68%.")]
    public string Value { get; init; } = string.Empty;

    /// <summary>
    /// Gets the short customer-facing label.
    /// </summary>
    [Description("A short label such as Total, Transactions, Remaining, or Money out.")]
    public string Label { get; init; } = string.Empty;

    /// <summary>
    /// Gets optional context for interpreting the value.
    /// </summary>
    [Description("Optional brief context such as than last month. Use an empty string when unnecessary.")]
    public string Context { get; init; } = string.Empty;

    /// <summary>
    /// Gets the semantic tone used to style the value.
    /// </summary>
    [Description("The semantic tone. Use Warning only for an amount or condition that requires attention.")]
    public FinancialChatTone Tone { get; init; } = FinancialChatTone.Neutral;
}
