using KMLabs.ZakaInsights.Agents.Models;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Interfaces;

/// <summary>Lets a provider own its client construction, and capability checks.</summary>
public interface IAgentProviderClientFactory
{
    /// <summary>Gets the stable configured provider key.</summary>
    string Key { get; }

    /// <summary>Checks whether a host-catalogued model is selectable with this adapter's configuration.</summary>
    bool IsInteractiveModelAvailable(string model);

    /// <summary>Returns an optional deployment explicitly configured via a legacy host setting.</summary>
    string? GetLegacyInteractiveDeployment() => null;

    /// <summary>Checks whether the provider can run the isolated public search flow.</summary>
    bool SupportsPublicWebSearch(string model);

    /// <summary>Creates a request-scoped client for the specified provider and model.</summary>
    IChatClient Create(AgentProviderClientRequest request);
}
