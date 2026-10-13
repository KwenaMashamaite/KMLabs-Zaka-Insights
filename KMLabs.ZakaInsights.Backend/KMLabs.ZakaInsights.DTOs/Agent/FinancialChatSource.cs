using System.ComponentModel;

namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>
/// Identifies a public source used to support an externally researched statement.
/// </summary>
public sealed class FinancialChatSource
{
    /// <summary>
    /// Gets the source page or publication title.
    /// </summary>
    [Description("The title of the public source used in the response.")]
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Gets the organisation responsible for publishing the source.
    /// </summary>
    [Description("The source publisher or responsible organisation when available.")]
    public string Publisher { get; init; } = string.Empty;

    /// <summary>
    /// Gets the direct public URL for the source.
    /// </summary>
    [Description("The direct absolute HTTP or HTTPS URL for the source.")]
    public string Url { get; init; } = string.Empty;

    /// <summary>
    /// Gets the source publication or last-updated date when available.
    /// </summary>
    [Description("The publication or last-updated date when the source reports one; otherwise null.")]
    public DateOnly? PublishedDate { get; init; }
}
