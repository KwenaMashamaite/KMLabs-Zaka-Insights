using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Registers the account capability exposed by the existing financial provider.</summary>
public sealed class CapitecBankAccountsToolProvider : IAgentToolProvider
{
    private readonly CapitecBankToolProvider _provider;

    /// <summary>Creates the Accounts capability provider without duplicating its financial reads.</summary>
    /// <param name="provider">The source of the account tools.</param>
    public CapitecBankAccountsToolProvider(CapitecBankToolProvider provider)
    {
        _provider = provider;
    }

    /// <inheritdoc />
    public string CapabilityKey => AccountsCapability.Key;

    /// <inheritdoc />
    public IReadOnlyList<AgentTool> GetTools()
    {
        return _provider.GetAccountTools();
    }
}
