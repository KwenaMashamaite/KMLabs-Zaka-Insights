using System.ComponentModel;

namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>
/// Represents one ordered row in a structured financial table.
/// </summary>
[Description("One table row whose values follow the table column order.")]
public sealed class FinancialChatTableRow
{
    /// <summary>
    /// Gets the ordered display values for the row.
    /// </summary>
    [Description("Formatted plain-text values matching the table columns exactly.")]
    public IReadOnlyList<string> Values { get; init; } = [];
}
