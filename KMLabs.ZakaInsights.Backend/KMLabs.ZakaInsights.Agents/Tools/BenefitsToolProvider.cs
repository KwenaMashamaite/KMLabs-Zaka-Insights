using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Exposes employer-provided benefit data derived from imported statements.</summary>
public sealed class BenefitsToolProvider : IAgentToolProvider
{
    private readonly IBenefitsService _service;

    /// <summary>Initializes a new instance of the <see cref="BenefitsToolProvider"/> class.</summary>
    /// <param name="service">The benefits service for the signed-in user.</param>
    public BenefitsToolProvider(IBenefitsService service)
    {
        _service = service;
    }

    /// <inheritdoc />
    public string CapabilityKey => BenefitsCapability.Key;

    /// <inheritdoc />
    public IReadOnlyList<AgentTool> GetTools()
    {
        return [new AgentTool(BenefitsCapability.PetrolCard, BenefitsCapability.Operations.PetrolCardRead, AgentPermissionKind.Read, AIFunctionFactory.Create(GetPetrolCardsAsync))];
    }

    [Description("Gets all employer petrol-card benefits, company limits, imported statement periods, transactions, litres, and costs for the user.")]
    private async Task<string> GetPetrolCardsAsync(CancellationToken cancellationToken = default)
    {
        var cards = await _service.GetPetrolCardsAsync(cancellationToken);
        return cards.Count == 0 ? "No imported petrol card data found." : JsonSerializer.Serialize(cards);
    }
}
