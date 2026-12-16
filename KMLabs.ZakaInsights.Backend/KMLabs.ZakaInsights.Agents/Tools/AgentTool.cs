using System.Collections.Immutable;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>A model tool with an explicit permission scope, independent of its function metadata.</summary>
public sealed class AgentTool
{
    /// <summary>Creates the tagged descriptor selected by Financial Chat composition.</summary>
    /// <param name="key">The catalog operation key, including its capability and sub-area.</param>
    /// <param name="kind">The read or write access the tool requests.</param>
    /// <param name="function">The underlying function with its model schema.</param>
    /// <param name="additionalRequirements">Other catalog operations required by this composite operation.</param>
    public AgentTool(string key, AgentToolKind kind, AIFunction function, params string[] additionalRequirements)
    {
        Key = key;
        Kind = kind;
        Function = function;
        AdditionalRequirements = additionalRequirements.ToImmutableArray();
    }

    /// <summary>The stable catalog key this operation requires.</summary>
    public string Key { get; }

    /// <summary>The kind of access requested.</summary>
    public AgentToolKind Kind { get; }

    /// <summary>The underlying function.</summary>
    public AIFunction Function { get; }

    /// <summary>Secondary catalog keys that must also be authorized.</summary>
    public ImmutableArray<string> AdditionalRequirements { get; }
}
