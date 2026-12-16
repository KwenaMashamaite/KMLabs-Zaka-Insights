using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>The server-side execution boundary for registered Financial Chat writes.</summary>
public interface IAgentWriteApprovalGate
{
    /// <summary>Gets whether the application can collect or verify write approval.</summary>
    bool IsAvailable { get; }

    /// <summary>Handles a write through the server-owned preview or authorized commit flow.</summary>
    /// <param name="capabilityKey">The capability key of the trusted provider.</param>
    /// <param name="tool">The exact registered operation.</param>
    /// <param name="arguments">The original tool arguments to be validated by the registered provider.</param>
    /// <param name="ct">Cancels the request.</param>
    /// <returns>A safe status, never an approval identifier or a grant.</returns>
    Task<AgentWriteDecisionResult> RequestAsync(string capabilityKey, AgentTool tool, AIFunctionArguments arguments, CancellationToken ct);
}
