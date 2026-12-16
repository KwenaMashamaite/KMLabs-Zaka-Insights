using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Services;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Selects granted schemas and binds fresh owner-scoped authorization to delegated tool invocation.</summary>
public sealed class AgentToolComposer
{
    private readonly IEnumerable<IAgentToolProvider> _toolProviders;
    private readonly AgentPermissionService _permissions;
    private readonly FinancialChatActivity _activity;
    private readonly FinancialToolOutcomeAdapter _outcomes;

    /// <summary>Creates the interactive tool composer from registered providers and guards.</summary>
    /// <param name="toolProviders">DI-registered financial capability providers.</param>
    /// <param name="permissions">Resolves current interactive account permissions.</param>
    /// <param name="activity">Reports actual authorized tool activity.</param>
    /// <param name="outcomes">Converts tool failures to the existing typed outcome contract.</param>
    public AgentToolComposer(IEnumerable<IAgentToolProvider> toolProviders, AgentPermissionService permissions,
        FinancialChatActivity activity, FinancialToolOutcomeAdapter outcomes)
    {
        _toolProviders = toolProviders;
        _permissions = permissions;
        _activity = activity;
        _outcomes = outcomes;
    }

    /// <summary>Composes only granted functions and binds an independent check to the delegation.</summary>
    /// <param name="grants">A resolved immutable account grant snapshot.</param>
    /// <param name="canDelegate">A fresh check for at least one still-granted original operation.</param>
    /// <returns>Functions and schemas safe to pass to the data specialist.</returns>
    public IReadOnlyList<AITool> Compose(AgentPermissionSet grants, out Func<CancellationToken, Task<bool>> canDelegate)
    {
        var descriptors = _toolProviders.SelectMany(provider => provider.GetTools())
            .Where(grants.Allows).ToArray();

        canDelegate = async ct =>
        {
            var fresh = await _permissions.ResolveAsync(ct);
            return fresh.Owner == grants.Owner && descriptors.Any(fresh.Allows);
        };
        if (descriptors.Length == 0)
        {
            return [];
        }

        return descriptors.Select(descriptor =>
        {
            var reported = new ActivityReportingFinancialFunction(descriptor.Function, _activity);
            var secured = new AuthorizedAgentFunction(reported, async ct =>
            {
                var fresh = await _permissions.ResolveAsync(ct);
                return fresh.Owner == grants.Owner && fresh.Allows(descriptor);
            });
            return (AITool)new OutcomeReportingFinancialFunction(secured, _outcomes);
        }).ToList();
    }
}
