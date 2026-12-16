using KMLabs.ZakaInsights.Agents.Interfaces;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Definitions;

/// <summary>Defines a named, isolated agent with no interactive chat history.</summary>
public abstract class HeadlessAgent
{
    private readonly IHeadlessAgentRunner _runner;

    /// <summary>Initializes an agent definition using the shared headless runner.</summary>
    /// <param name="runner">The runner used to execute single-purpose tasks.</param>
    protected HeadlessAgent(IHeadlessAgentRunner runner)
    {
        _runner = runner;
    }

    /// <summary>Gets the stable diagnostic name.</summary>
    protected abstract string Name { get; }

    /// <summary>Gets the agent's single responsibility.</summary>
    protected abstract string Description { get; }

    /// <summary>Gets the task-specific system instructions.</summary>
    protected abstract string Instructions { get; }

    /// <summary>Runs one isolated task with the tools explicitly granted by the definition.</summary>
    protected Task<string> RunAsync(string task, IReadOnlyList<AITool> tools, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(task);
        ArgumentNullException.ThrowIfNull(tools);

        return _runner.RunAsync(Name, Description, Instructions, task, tools, ct);
    }
}
