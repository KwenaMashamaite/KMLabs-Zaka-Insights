using System.Text.Json;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Approvals;

/// <summary>Creates trusted write proposals and consumes a single authenticated, state-bound decision.</summary>
public sealed class FinancialChatWriteApprovalService : IAgentWriteApprovalGate
{
    private readonly AgentWriteProposalStore _store;
    private readonly IAgentPermissionService _permissions;
    private readonly IEnumerable<IAgentToolProvider> _providers;
    private readonly IInteractiveAgentUserContext _currentUser;
    private readonly IUserSettingsService _settings;
    private readonly TimeProvider _clock;
    private string? _session;
    private string? _owner;
    private Guid _turn;

    internal FinancialChatWriteApprovalService(AgentWriteProposalStore store, IAgentPermissionService permissions,
         IEnumerable<IAgentToolProvider> providers, IInteractiveAgentUserContext currentUser,
        IUserSettingsService settings, TimeProvider clock)
    {
        _store = store;
        _permissions = permissions;
        _providers = providers;
        _currentUser = currentUser;
        _settings = settings;
        _clock = clock;
    }

    /// <inheritdoc />
    public bool IsAvailable => !string.IsNullOrWhiteSpace(_currentUser.AuthenticatedUserId);

    /// <summary>Binds a server-created conversation turn and supersedes its old pending proposal.</summary>
    /// <param name="sessionId">The restored or newly created conversation ID.</param>
    public void BeginTurn(string sessionId)
    {
        _owner = _currentUser.AuthenticatedUserId;
        _session = sessionId;
        _turn = _owner is null ? Guid.Empty : _store.Begin(_owner, sessionId);
    }

    /// <summary>Gets this request's trusted proposal, separate from the model response.</summary>
    /// <returns>The proposal to display, if one was issued.</returns>
    public AgentWriteApproval? GetPending()
    {
        return _owner is not null && _session is not null ? _store.Get(_owner, _session, _turn)?.Approval : null;
    }

    /// <inheritdoc />
    public async Task<AgentWriteDecisionResult> RequestAsync(string capabilityKey, AgentTool tool, AIFunctionArguments arguments, CancellationToken ct)
    {
        if (_session is null || _owner is null || _currentUser.AuthenticatedUserId != _owner ||
            tool.WriteContract is not { } contract || tool.Kind != AgentPermissionKind.Write ||
            !_store.IsCurrent(_owner, _session, _turn))
        {
            return new("unavailable");
        }

        var grants = await _permissions.GetPermissionSetAsync(_owner, ct);
        if (!tool.IsAllowed(capabilityKey, grants))
        {
            return new("unavailable");
        }

        var stored = JsonSerializer.SerializeToElement(arguments.ToDictionary(item => item.Key, item => item.Value));
        if (stored.GetRawText().Length > 8192)
        {
            return new("unavailable");
        }

        var inputs = RestoreArguments(stored);
        var plan = await contract.PrepareAsync(inputs, ct);
        if (!Valid(plan) || !_store.IsCurrent(_owner, _session, _turn))
        {
            return new("unavailable");
        }

        var preview = plan!;
        if (contract.MutationKind != AgentMutationKind.Delete && !preview.ManualOnly && contract.AllowsAutoApproval &&
            await _settings.IsFinancialChatAutoWriteApprovalEnabledAsync(ct))
        {
            return _store.TryClaimAuto(_owner, _session, _turn)
                ? await CommitAsync(capabilityKey, tool, contract, preview, inputs, _owner, ct)
                : new("unavailable");
        }

        var approval = new AgentWriteApproval(Guid.NewGuid().ToString("N"), _session,
            AgentCapabilityCatalog.FindOperation(capabilityKey, tool.SubAreaKey, tool.OperationKey)!.Name, preview.Target, preview.Changes.ToArray(),
            _clock.GetUtcNow().AddMinutes(5));
        var proposal = new AgentWriteProposal(_owner, _turn, approval, capabilityKey, tool.SubAreaKey, tool.OperationKey, contract.MutationKind, stored,
            preview with { Changes = preview.Changes.ToArray() });
        return new(_store.TryPropose(proposal) ? "pending" : "unavailable");
    }

    /// <summary>Consumes an exact owner/session-bound decision once and revalidates state and grants before committing.</summary>
    /// <param name="approvalId">The opaque decision identifier returned by the server.</param>
    /// <param name="request">The explicit decision for this conversation.</param>
    /// <param name="ct">Cancels the request; a consumed approval is never reused on retry.</param>
    /// <returns>Applied, rejected or unavailable.</returns>
    public async Task<AgentWriteDecisionResult> DecideAsync(string approvalId, DecideAgentWriteApprovalRequest request, CancellationToken ct)
    {
        var owner = _currentUser.AuthenticatedUserId;
        var pending = owner is null ? null : _store.Take(owner, request.SessionId, approvalId);
        if (owner is null || pending is null)
        {
            return new("unavailable");
        }

        if (!request.Approve)
        {
            return new("rejected");
        }

        var matching = _providers.Where(provider => provider.CapabilityKey == pending.CapabilityKey)
            .SelectMany(provider => provider.GetTools())
            .Where(tool => tool.SubAreaKey == pending.SubAreaKey && tool.OperationKey == pending.OperationKey &&
                tool.Kind == AgentPermissionKind.Write && tool.WriteContract?.MutationKind == pending.Kind)
            .ToArray();
        if (matching is not [var descriptor] || descriptor.WriteContract is not { } contract)
        {
            return new("unavailable");
        }

        var arguments = RestoreArguments(pending.Arguments);
        return await CommitAsync(pending.CapabilityKey, descriptor, contract, pending.Plan, arguments, owner, ct);
    }

    private async Task<AgentWriteDecisionResult> CommitAsync(string capabilityKey, AgentTool tool, AgentWriteContract contract,
        AgentWritePlan expected, AIFunctionArguments arguments, string owner, CancellationToken ct)
    {
        if (_currentUser.AuthenticatedUserId != owner)
        {
            return new("unavailable");
        }

        var grants = await _permissions.GetPermissionSetAsync(owner, ct);
        if (!tool.IsAllowed(capabilityKey, grants))
        {
            return new("unavailable");
        }

        var fresh = await contract.PrepareAsync(arguments, ct);
        if (fresh is null || fresh.StateToken != expected.StateToken || fresh.Target != expected.Target ||
            !fresh.Changes.SequenceEqual(expected.Changes, StringComparer.Ordinal) || fresh.ManualOnly != expected.ManualOnly)
        {
            return new("unavailable");
        }

        ct.ThrowIfCancellationRequested();
        return new(await contract.CommitAsync(arguments, expected.StateToken, ct) ? "applied" : "unavailable");
    }

    private static bool Valid(AgentWritePlan? plan)
    {
        return plan is not null && !string.IsNullOrWhiteSpace(plan.Target) && plan.Target.Length <= 160 &&
            !string.IsNullOrWhiteSpace(plan.StateToken) && plan.StateToken.Length <= 256 &&
            plan.Changes.Count is > 0 and <= 12 &&
            plan.Changes.All(change => !string.IsNullOrWhiteSpace(change) && change.Length <= 300);
    }

    private static AIFunctionArguments RestoreArguments(JsonElement element)
    {
        var result = new AIFunctionArguments();
        foreach (var property in element.EnumerateObject())
        {
            result[property.Name] = property.Value.Clone();
        }
        return result;
    }
}
