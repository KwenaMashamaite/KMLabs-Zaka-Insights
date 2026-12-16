using KMLabs.ZakaInsights.Agents.Interfaces;

namespace KMLabs.ZakaInsights.Agents.Clients;

/// <summary>Resolves independently registered providers by their stable keys.</summary>
public sealed class AgentProviderRegistry(IEnumerable<IAgentProviderClientFactory> providers)
{
    private readonly IReadOnlyDictionary<string, IAgentProviderClientFactory> _providers =
        providers.ToDictionary(provider => provider.Key, StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets all registered provider adapters.</summary>
    public IEnumerable<IAgentProviderClientFactory> Providers => _providers.Values;

    /// <summary>Finds the declared provider or returns null; never silently substitutes another provider.</summary>
    public IAgentProviderClientFactory? Find(string? key) =>
        string.IsNullOrWhiteSpace(key) ? null : _providers.GetValueOrDefault(key.Trim());

    /// <summary>Gets the configured provider or rejects an unregistered configuration.</summary>
    public IAgentProviderClientFactory GetRequired(string key) =>
        Find(key) ?? throw new InvalidOperationException("The configured assistant provider is not registered.");
}
