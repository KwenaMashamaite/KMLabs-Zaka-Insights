namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>The signed-in user's preferred handling of follow-ups during a response.</summary>
/// <param name="Mode">Queue or Send immediately.</param>
public sealed record FinancialChatFollowUpSettings(string Mode)
{
    /// <summary>Run follow-ups in the order submitted after the active response.</summary>
    public const string Queue = "queue";

    /// <summary>Interrupt the active response and then send the follow-up.</summary>
    public const string Immediate = "immediate";
}
