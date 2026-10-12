using System.ComponentModel;

namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>
/// Identifies an imported transaction referenced by a financial assistant answer.
/// </summary>
[Description("An exact imported transaction used in the answer.")]
public sealed class FinancialChatTransactionReference
{
    /// <summary>
    /// Gets the financial provider key that owns the transaction.
    /// </summary>
    [Description("The exact provider key returned by the transaction tool.")]
    public string Provider { get; init; } = string.Empty;

    /// <summary>
    /// Gets the provider transaction identifier.
    /// </summary>
    [Description("The exact transaction identifier returned by the transaction tool.")]
    public int TransactionId { get; init; }

    /// <summary>
    /// Gets the imported transaction date.
    /// </summary>
    [Description("The exact transaction date returned by the transaction tool.")]
    public DateTime Date { get; init; }
}
