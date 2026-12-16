using System.Collections.Immutable;
using KMLabs.ZakaInsights.Agents.Tools;

namespace KMLabs.ZakaInsights.Agents.Permissions;

/// <summary>An immutable snapshot of the current account’s Financial Chat tool grants.</summary>
public sealed class AgentPermissionSet
{
    private readonly ImmutableHashSet<string> _allowed;

    /// <summary>Creates an owner-bound snapshot with supported, allowed operation keys.</summary>
    /// <param name="owner">The authenticated account identifier.</param>
    /// <param name="allowed">The resolved operation keys.</param>
    public AgentPermissionSet(string owner, IEnumerable<string> allowed)
    {
        Owner = owner;
        _allowed = allowed.ToImmutableHashSet(StringComparer.Ordinal);
    }

    /// <summary>The authenticated account bound to these grants.</summary>
    public string Owner { get; }

    /// <summary>Checks whether a known read operation is granted.</summary>
    /// <param name="key">The exact operation key.</param>
    /// <returns>Whether the operation is allowed.</returns>
    public bool Allows(string key)
    {
        return !string.IsNullOrWhiteSpace(Owner) && _allowed.Contains(key) &&
            AgentCapabilityCatalog.Operations.ContainsKey(key);
    }

    /// <summary>Checks a descriptor, including all additional operation grants.</summary>
    /// <param name="tool">The explicitly tagged tool descriptor.</param>
    /// <returns>Whether the complete descriptor is authorized.</returns>
    public bool Allows(AgentTool tool)
    {
        return tool.Kind == AgentToolKind.Read && Allows(tool.Key) &&
            tool.AdditionalRequirements.All(Allows) && AgentCapabilityCatalog.GetRequirements(tool.Key).All(Allows);
    }
}
