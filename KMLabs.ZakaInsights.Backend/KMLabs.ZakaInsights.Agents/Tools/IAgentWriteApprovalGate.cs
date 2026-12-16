using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Server-side approval boundary for future Financial Chat mutations.</summary>
public interface IAgentWriteApprovalGate
{
    /// <summary>Gets whether the current application can collect or verify write approval.</summary>
    bool IsAvailable { get; }

    /// <summary>Verifies authorization to execute the exact proposed write, separately from permission to use the tool.</summary>
    /// <param name="tool">The registered mutation.</param>
    /// <param name="arguments">The exact arguments prepared for the authorized operation.</param>
    /// <param name="ct">Cancels approval verification.</param>
    /// <returns>True only when server-managed approval covers this invocation.</returns>
    Task<bool> IsExecutionApprovedAsync(AgentTool tool, AIFunctionArguments arguments, CancellationToken ct);
}
