namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>
/// Identifies the visual meaning of a structured response value or finding.
/// </summary>
public enum FinancialChatTone
{
    /// <summary>
    /// Indicates factual information without a positive or warning implication.
    /// </summary>
    Neutral = 0,

    /// <summary>
    /// Indicates favourable progress or an outcome worth reinforcing.
    /// </summary>
    Positive = 1,

    /// <summary>
    /// Indicates a risk, exception, or condition requiring attention.
    /// </summary>
    Warning = 2
}
