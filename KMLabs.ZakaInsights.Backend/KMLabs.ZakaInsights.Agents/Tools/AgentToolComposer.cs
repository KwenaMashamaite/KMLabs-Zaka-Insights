using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Selects granted schemas and binds fresh owner-scoped authorization to delegated tool invocation.</summary>
public sealed class AgentToolComposer
{
    private readonly IEnumerable<IAgentToolProvider> _toolProviders;
    private readonly IAgentPermissionService _permissions;
    private readonly IInteractiveAgentUserContext _currentUser;
    private readonly FinancialChatActivity _activity;
    private readonly FinancialToolOutcomeAdapter _outcomes;
    private readonly IAgentWriteApprovalGate? _writeApproval;
    private readonly ILogger<AgentToolComposer>? _logger;

    /// <summary>Creates the interactive tool composer from registered providers and guards.</summary>
    /// <param name="toolProviders">DI-registered financial capability providers.</param>
    /// <param name="permissions">Resolves current interactive account permissions.</param>
    /// <param name="currentUser">Verifies the interactive account before every call.</param>
    /// <param name="activity">Reports actual authorized tool activity.</param>
    /// <param name="outcomes">Converts tool failures to the existing typed outcome contract.</param>
    /// <param name="writeApprovalGates">The registered approval implementation; absent or ambiguous registration disables writes.</param>
    public AgentToolComposer(IEnumerable<IAgentToolProvider> toolProviders, IAgentPermissionService permissions,
        IInteractiveAgentUserContext currentUser,
        FinancialChatActivity activity, FinancialToolOutcomeAdapter outcomes,
        IEnumerable<IAgentWriteApprovalGate>? writeApprovalGates = null,
        ILogger<AgentToolComposer>? logger = null)
    {
        _toolProviders = toolProviders;
        _permissions = permissions;
        _currentUser = currentUser;
        _activity = activity;
        _outcomes = outcomes;
        _logger = logger;
        var gates = writeApprovalGates?.Take(2).ToArray();
        _writeApproval = gates is [var gate] ? gate : null;
    }

    /// <summary>Composes only granted functions and binds an independent check to the delegation.</summary>
    /// <param name="grants">A resolved immutable account grant snapshot.</param>
    /// <param name="owner">The authenticated account that owns the snapshot.</param>
    /// <param name="canDelegate">A fresh check for at least one still-granted original operation.</param>
    /// <returns>Functions and schemas safe to pass to the data specialist.</returns>
    public IReadOnlyList<AITool> Compose(AgentPermissionSet grants, string owner, out Func<CancellationToken, Task<bool>> canDelegate)
    {
        var descriptors = _toolProviders
            .SelectMany(provider => provider.GetTools().Select(tool => (provider.CapabilityKey, Tool: tool)))
            .Where(candidate => candidate.Tool.IsAllowed(candidate.CapabilityKey, grants) && IsAvailable(candidate.Tool))
            .ToArray();

        canDelegate = async ct =>
        {
            if (!IsCurrentOwner(owner))
            {
                return false;
            }

            var fresh = await _permissions.GetPermissionSetAsync(owner, ct);
            return descriptors.Any(candidate => candidate.Tool.IsAllowed(candidate.CapabilityKey, fresh) && IsAvailable(candidate.Tool));
        };
        if (descriptors.Length == 0)
        {
            return [];
        }

        return descriptors.Select(candidate =>
        {
            var descriptor = candidate.Tool;
            AIFunction executor = descriptor.Kind == AgentPermissionKind.Read
                ? descriptor.Function
                : new AgentWriteRequestFunction(candidate.CapabilityKey, descriptor, _writeApproval!);
            var reported = new ActivityReportingFinancialFunction(executor, _activity);
            var secured = new AuthorizedAgentFunction(reported, async (arguments, ct) =>
            {
                if (!IsCurrentOwner(owner))
                {
                    return false;
                }

                var fresh = await _permissions.GetPermissionSetAsync(owner, ct);
                if (!descriptor.IsAllowed(candidate.CapabilityKey, fresh) || !IsAvailable(descriptor))
                {
                    return false;
                }

                if (descriptor.Kind == AgentPermissionKind.Read)
                {
                    return true;
                }

                return true;
            });
            return (AITool)new OutcomeReportingFinancialFunction(new DiagnosticFinancialFunction(secured, _logger), _outcomes);
        }).ToList();
    }

    private bool IsCurrentOwner(string owner)
    {
        return !string.IsNullOrWhiteSpace(owner) && string.Equals(owner, _currentUser.AuthenticatedUserId, StringComparison.Ordinal);
    }

    private bool IsAvailable(AgentTool tool)
    {
        return tool.Kind == AgentPermissionKind.Read || (tool.WriteContract is not null && _writeApproval?.IsAvailable == true);
    }
}
