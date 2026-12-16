using System.Collections.Immutable;
using KMLabs.ZakaInsights.Agents.Tools;

namespace KMLabs.ZakaInsights.Agents.Permissions;

/// <summary>An immutable snapshot of the current account’s Financial Chat tool grants.</summary>
public sealed class AgentPermissionSet
{
    private readonly ImmutableHashSet<string> _allowed;
    private readonly AgentCapabilityCatalog _catalog;

    /// <summary>Creates an owner-bound snapshot with supported, allowed operation keys.</summary>
    /// <param name="owner">The authenticated account identifier.</param>
    /// <param name="allowed">The resolved operation keys.</param>
    /// <param name="catalog">The capability catalog from which grants were resolved.</param>
    internal AgentPermissionSet(string owner, IEnumerable<string> allowed, AgentCapabilityCatalog catalog)
    {
        Owner = owner;
        _catalog = catalog;
        _allowed = allowed.ToImmutableHashSet(StringComparer.Ordinal);
    }

    /// <summary>The authenticated account bound to these grants.</summary>
    public string Owner { get; }

    /// <summary>Checks whether a known operation is granted.</summary>
    /// <param name="key">The exact operation key.</param>
    /// <returns>Whether the operation is allowed.</returns>
    public bool Allows(string key)
    {
        return !string.IsNullOrWhiteSpace(Owner) && _allowed.Contains(key) &&
            _catalog.GetKind(key) is not null;
    }

    /// <summary>Checks a descriptor, including all additional operation grants.</summary>
    /// <param name="tool">The explicitly tagged tool descriptor.</param>
    /// <returns>Whether the complete descriptor is authorized.</returns>
    public bool Allows(AgentTool tool)
    {
        return _catalog.GetKind(tool.Key) == tool.Kind && Allows(tool.Key) &&
            tool.AdditionalRequirements.All(Allows) && _catalog.GetRequirements(tool.Key).All(Allows);
    }
}
