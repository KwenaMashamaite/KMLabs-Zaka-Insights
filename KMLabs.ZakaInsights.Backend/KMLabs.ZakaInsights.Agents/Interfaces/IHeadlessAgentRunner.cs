using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Interfaces;

/// <summary>Runs named, single-purpose agents without an interactive conversation.</summary>
public interface IHeadlessAgentRunner
{
    /// <summary>Runs one isolated task with only explicitly supplied tools.</summary>
    /// <param name="name">The stable diagnostic agent name.</param>
    /// <param name="description">The agent's single responsibility.</param>
    /// <param name="instructions">The system instructions for this task.</param>
    /// <param name="task">The task prompt.</param>
    /// <param name="tools">The exact tools permitted for this run.</param>
    /// <param name="ct">Cancels the run.</param>
    /// <returns>The response text without conversation state.</returns>
    Task<string> RunAsync(string name, string description, string instructions, string task,
        IReadOnlyList<AITool> tools, CancellationToken ct = default);
}
