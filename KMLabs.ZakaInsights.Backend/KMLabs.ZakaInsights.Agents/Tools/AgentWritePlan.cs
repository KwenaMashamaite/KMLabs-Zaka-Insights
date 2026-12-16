namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>A trusted provider preview and the authoritative state that makes its exact write valid.</summary>
/// <param name="Target">A safe target label for the user, derived from the owned record.</param>
/// <param name="Changes">Safe user-visible values and effects, never model-written prose or masked credentials.</param>
/// <param name="StateToken">An opaque provider-owned concurrency discriminator, not returned to clients.</param>
/// <param name="ManualOnly">Whether this plan must be explicitly approved even under Auto approve.</param>
public sealed record AgentWritePlan(string Target, IReadOnlyList<string> Changes, string StateToken, bool ManualOnly = true);
