using System.ComponentModel;

namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>
/// Represents tabular financial results with explicit columns and rows.
/// </summary>
[Description("A compact financial data table with aligned columns and rows.")]
public sealed class FinancialChatTable
{
    /// <summary>
    /// Gets the optional table heading.
    /// </summary>
    [Description("A short optional title. Use an empty string when the summary already supplies enough context.")]
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Gets the ordered customer-facing column labels.
    /// </summary>
    [Description("Two to five concise column labels.")]
    public IReadOnlyList<string> Columns { get; init; } = [];

    /// <summary>
    /// Gets rows whose values follow the column order.
    /// </summary>
    [Description("Up to eight rows. Every row must contain exactly one value for every column.")]
    public IReadOnlyList<FinancialChatTableRow> Rows { get; init; } = [];
}
