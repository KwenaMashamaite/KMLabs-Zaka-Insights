using Microsoft.Extensions.AI;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Exposes the tool schema but routes mutation execution only through the trusted approval boundary.</summary>
internal sealed class AgentWriteRequestFunction(string capabilityKey, AgentTool tool, IAgentWriteApprovalGate gate) : AIFunction
{
    public override string Name => tool.Function.Name;
    public override string Description => tool.Function.Description;
    public override JsonElement JsonSchema => tool.Function.JsonSchema;
    public override IReadOnlyDictionary<string, object?> AdditionalProperties => tool.Function.AdditionalProperties;

    protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        return JsonSerializer.Serialize(await gate.RequestAsync(capabilityKey, tool, arguments, cancellationToken), JsonSerializerOptions.Web);
    }
}
