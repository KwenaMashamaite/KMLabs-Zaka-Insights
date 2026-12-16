using System.ComponentModel;

namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>
/// Represents a financial assistant answer as semantic blocks rather than presentation markup.
/// </summary>
[Description("A financial answer composed of semantic blocks for a rich application UI. Never put Markdown tables, pipe-delimited rows, HTML, or ASCII layouts in any text field.")]
public sealed class FinancialChatResponse
{
    /// <summary>
    /// Gets the concise opening statement that directly answers the user's question.
    /// </summary>
    [Description("A concise opening sentence that directly answers the question. Use plain text only.")]
    public string Summary { get; init; } = string.Empty;

    /// <summary>
    /// Gets the primary values that deserve visual emphasis.
    /// </summary>
    [Description("Zero to three primary values that deserve visual emphasis. Return an empty array when metrics are not useful.")]
    public IReadOnlyList<FinancialChatMetric> Metrics { get; init; } = [];

    /// <summary>
    /// Gets an optional comparison or transaction table.
    /// </summary>
    [Description("An optional table for genuinely tabular results. Use null when a table is unnecessary.")]
    public FinancialChatTable? Table { get; init; }

    /// <summary>
    /// Gets important findings that require additional attention.
    /// </summary>
    [Description("Zero to three notable findings, risks, or positive outcomes. Return an empty array when there are none.")]
    public IReadOnlyList<FinancialChatHighlight> Highlights { get; init; } = [];

    /// <summary>
    /// Gets supporting explanatory points.
    /// </summary>
    [Description("Short supporting points that add useful context without repeating the summary or metrics. Plain text only.")]
    public IReadOnlyList<string> Details { get; init; } = [];

    /// <summary>
    /// Gets the public references that support externally researched statements.
    /// </summary>
    [Description("Public sources used for externally researched claims. Return an empty array when no external research was used.")]
    public IReadOnlyList<FinancialChatSource> Sources { get; init; } = [];

    /// <summary>
    /// Gets an optional related application page that helps the user continue.
    /// </summary>
    [Description("An optional related application page. Use null when no page is directly relevant.")]
    public FinancialChatRelatedPage? RelatedPage { get; init; }

    /// <summary>Gets exact destinations injected by the application after successful writes.</summary>
    public IReadOnlyList<FinancialChatRecordDestination> WriteDestinations { get; init; } = [];

}
