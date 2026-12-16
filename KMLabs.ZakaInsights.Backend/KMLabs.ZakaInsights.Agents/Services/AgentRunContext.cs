namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>Propagates per-execution presentation only; this value is never used for authorization.</summary>
public static class AgentRunContext
{
    /// <summary>The header carrying the limited interactive presentation hint.</summary>
    public const string Header = "X-Zaka-Client-Origin";

    private static readonly AsyncLocal<AgentRunOrigin> Origin = new();

    /// <summary>Gets the origin of the current execution, or Unknown when not established.</summary>
    public static AgentRunOrigin Current => Origin.Value;

    /// <summary>Resolves only the supported Web and Mobile hints for a verified interactive user session.</summary>
    public static IDisposable BeginInteractive(string? hint, bool isSession) =>
        Begin(isSession ? hint switch
        {
            "web" => AgentRunOrigin.Web,
            "mobile" => AgentRunOrigin.Mobile,
            _ => AgentRunOrigin.Unknown
        } : AgentRunOrigin.Unknown);

    /// <summary>Establishes System origin at an explicit backend headless execution boundary.</summary>
    public static IDisposable BeginSystem() => Begin(AgentRunOrigin.System);

    /// <summary>Supplies trusted current platform instructions without saving the value to chat history.</summary>
    public static string InstructionsForCurrentRun() => Current switch
    {
        AgentRunOrigin.Web => "Current execution origin: Web. Use clear web-friendly presentation. This only affects presentation.",
        AgentRunOrigin.Mobile => "Current execution origin: Mobile. Prefer short sections and scannable answers for a smaller screen. This only affects presentation.",
        AgentRunOrigin.System => "Current execution origin: System (headless). Do not address an interactive user or rely on frontend controls.",
        _ => "Current execution origin: Unknown. Use neutral, concise presentation without assuming a particular client."
    };

    private static IDisposable Begin(AgentRunOrigin value)
    {
        var saved = Origin.Value;
        Origin.Value = value;
        return new Scope(saved);
    }

    private sealed class Scope(AgentRunOrigin previous) : IDisposable
    {
        public void Dispose() => Origin.Value = previous;
    }
}
