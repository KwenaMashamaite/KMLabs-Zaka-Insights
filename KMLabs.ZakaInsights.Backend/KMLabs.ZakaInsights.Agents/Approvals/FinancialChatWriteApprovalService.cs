using System.Text.Json;
using KMLabs.ZakaInsights.Agents.Services;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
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
    private readonly ILogger<FinancialChatWriteApprovalService>? _logger;
    private string? _session;
    private string? _owner;
    private Guid _turn;
    private volatile bool _writeOutcomeUnknown;

    internal bool WriteOutcomeUnknown => _writeOutcomeUnknown;

    internal void AbandonTurn()
    {
        if (_owner is not null && _session is not null) _store.Abandon(_owner, _session, _turn);
    }

    internal FinancialChatWriteApprovalService(AgentWriteProposalStore store, IAgentPermissionService permissions,
         IEnumerable<IAgentToolProvider> providers, IInteractiveAgentUserContext currentUser,
        IUserSettingsService settings, TimeProvider clock, ILogger<FinancialChatWriteApprovalService>? logger = null)
    {
        _store = store;
        _permissions = permissions;
        _providers = providers;
        _currentUser = currentUser;
        _settings = settings;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsAvailable => !string.IsNullOrWhiteSpace(_currentUser.AuthenticatedUserId);

    /// <summary>Binds a server-created conversation turn and supersedes its old pending proposal.</summary>
    /// <param name="sessionId">The restored or newly created conversation ID.</param>
    public void BeginTurn(string sessionId)
    {
        _completedRecords.Clear();
        _writeOutcomeUnknown = false;
        _owner = _currentUser.AuthenticatedUserId;
        _session = sessionId;
        _turn = _owner is null ? Guid.Empty : _store.Begin(_owner, sessionId);
    }

    private readonly System.Collections.Concurrent.ConcurrentQueue<FinancialChatRecordDestination> _completedRecords = new();

    /// <summary>Gets the exact records committed during this agent turn.</summary>
    public IReadOnlyList<FinancialChatRecordDestination> GetCompletedRecords() => _completedRecords.Distinct().ToArray();

    /// <summary>Gets this request's trusted proposal, separate from the model response.</summary>
    /// <returns>The proposal to display, if one was issued.</returns>
    public AgentWriteApproval? GetPending()
    {
        return _owner is not null && _session is not null ? _store.Get(_owner, _session, _turn)?.Approval : null;
    }

    /// <summary>Seals this turn's pending bulk proposals before the response is sent.</summary>
    /// <returns>The immutable proposal group to review.</returns>
    public AgentWriteApprovalGroup? SealPendingGroup()
    {
        return _owner is not null && _session is not null ? _store.Seal(_owner, _session, _turn) : null;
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
        var autoApproval = await _settings.IsFinancialChatAutoWriteApprovalEnabledAsync(ct);
        if (contract.MutationKind != AgentMutationKind.Delete && !preview.ManualOnly && contract.AllowsAutoApproval && autoApproval)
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
        var bulk = !autoApproval && await _settings.IsFinancialChatBulkDecisionsEnabledAsync(ct);
        return new(_store.TryPropose(proposal, bulk) ? "pending" : "unavailable");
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

        return await CommitProposalAsync(pending, owner, ct);
    }

    /// <summary>Claims the full immutable group before executing any of its independent operations.</summary>
    /// <param name="groupId">The opaque group decision identifier.</param>
    /// <param name="request">The exact reviewed membership and explicit decision.</param>
    /// <param name="ct">Cancels the request.</param>
    /// <returns>The decision and independent results, never an atomic-write claim.</returns>
    public async Task<AgentWriteGroupDecisionResult> DecideGroupAsync(string groupId, DecideAgentWriteGroupRequest request, CancellationToken ct)
    {
        var owner = _currentUser.AuthenticatedUserId;
        if (owner is null || request.ItemIds is null || request.ItemIds.Length is < 1 or > 12 ||
            (request.Approve && (await _settings.IsFinancialChatAutoWriteApprovalEnabledAsync(ct) ||
                !await _settings.IsFinancialChatBulkDecisionsEnabledAsync(ct))))
        {
            return new("unavailable", []);
        }

        var group = _store.TakeGroup(owner, request.SessionId, groupId, request.ItemIds);
        if (group is null)
        {
            return new("unavailable", []);
        }

        var results = new List<AgentWriteGroupItemResult>(group.Count);
        foreach (var proposal in group)
        {
            if (!request.Approve)
            {
                results.Add(new(proposal.Approval.Id, "rejected"));
                continue;
            }

            if (ct.IsCancellationRequested)
            {
                results.Add(new(proposal.Approval.Id, "unavailable"));
                continue;
            }

            try
            {
                var outcome = await CommitProposalAsync(proposal, owner, ct);
                results.Add(new(proposal.Approval.Id, outcome.Status, outcome.Destination));
            }
            catch (Exception)
            {
                // A transport or service failure cannot confirm whether that individual write committed.
                results.Add(new(proposal.Approval.Id, "unknown"));
            }
        }

        return new(request.Approve ? "accepted" : "rejected", results);
    }

    private async Task<AgentWriteDecisionResult> CommitProposalAsync(AgentWriteProposal pending, string owner, CancellationToken ct)
    {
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
        using var span = FinancialChatDiagnostics.Start("financial_chat.write_commit");
        var timer = Stopwatch.StartNew();
        var outcome = "failed";
        AgentWriteCompletion completion;
        try
        {
            completion = contract.CommitWithRecordAsync is { } commitWithRecord
                ? await commitWithRecord(arguments, expected.StateToken, ct)
                : new AgentWriteCompletion(await contract.CommitAsync(arguments, expected.StateToken, ct));
            outcome = completion.Applied ? "complete" : "unavailable";
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            outcome = "cancelled";
            _writeOutcomeUnknown = true;
            throw;
        }
        catch
        {
            _writeOutcomeUnknown = true;
            throw;
        }
        finally
        {
            FinancialChatDiagnostics.Record(_logger, span, tool.Function.Name, outcome, timer.ElapsedMilliseconds);
        }
        if (!completion.Applied)
        {
            return new("unavailable");
        }

        var destination = contract.MutationKind != AgentMutationKind.Delete && completion.Destination is { IsValid: true }
            ? completion.Destination : null;
        if (destination is not null)
        {
            _completedRecords.Enqueue(destination);
        }

        if (destination is null) _writeOutcomeUnknown = true;
        return new("applied", destination);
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
