namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Non-secret requirements for one provider client.</summary>
/// <param name="Model">The selected host or validated catalog model.</param>
/// <param name="UseHostedTools">Whether this client needs the provider's hosted-tool interface.</param>
/// <param name="SingleAttempt">Whether the caller owns retry behavior.</param>
/// <param name="IsInteractiveOverride">Whether interactive catalog behavior should be applied.</param>
/// <param name="Reasoning">The optional validated reasoning level.</param>
public sealed record AgentProviderClientRequest(string Model, bool UseHostedTools, bool SingleAttempt,
    bool IsInteractiveOverride, string? Reasoning);
