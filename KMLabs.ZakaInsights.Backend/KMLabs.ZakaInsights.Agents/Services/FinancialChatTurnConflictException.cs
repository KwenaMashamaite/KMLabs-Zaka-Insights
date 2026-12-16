namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>Indicates that another request owns the active conversation or this turn is not replayable.</summary>
public sealed class FinancialChatTurnConflictException : InvalidOperationException
{
    /// <summary>Creates a safe concurrency failure without including identifiers or private content.</summary>
    public FinancialChatTurnConflictException() : base("Financial Chat is still settling another turn.")
    {
    }
}
