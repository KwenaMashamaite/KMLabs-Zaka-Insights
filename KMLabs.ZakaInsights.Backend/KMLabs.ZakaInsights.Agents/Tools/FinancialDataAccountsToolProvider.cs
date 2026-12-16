using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Registers the account capability exposed by the existing financial provider.</summary>
public sealed class FinancialDataAccountsToolProvider : IAgentToolProvider
{
    private readonly FinancialDataToolProvider _provider;

    /// <summary>Creates the Accounts capability provider without duplicating its financial reads.</summary>
    /// <param name="provider">The source of the account tools.</param>
    public FinancialDataAccountsToolProvider(FinancialDataToolProvider provider)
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
