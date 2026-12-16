using KMLabs.ZakaInsights.DTOs.Agent;

namespace KMLabs.ZakaInsights.Agents.Approvals;

/// <summary>Bounded, process-local, single-use proposals. A restart or missing instance fails closed.</summary>
internal sealed class AgentWriteProposalStore(TimeProvider clock)
{
    private const int Capacity = 256;
    private readonly object _lock = new();
    private readonly Dictionary<(string Owner, string Session), (Guid Turn, DateTimeOffset Expires, AgentWriteProposal? Proposal)> _turns = new();

    private const int GroupLimit = 12;
    private readonly Dictionary<(string Owner, string Session), (List<AgentWriteProposal> Items, AgentWriteApprovalGroup? Sealed)> _groups = new();

    public Guid Begin(string owner, string session)
    {
        lock (_lock)
        {
            Prune();
            var key = (owner, session);
            if (!_turns.ContainsKey(key) && _turns.Count >= Capacity)
            {
                return Guid.Empty;
            }

            var turn = Guid.NewGuid();
            _groups.Remove(key);
            _turns[key] = (turn, clock.GetUtcNow().AddMinutes(5), null);
            return turn;
        }
    }

    public void Abandon(string owner, string session, Guid turn)
    {
        lock (_lock)
        {
            var key = (owner, session);
            if (_turns.TryGetValue(key, out var current) && current.Turn == turn)
            {
                _turns.Remove(key);
                _groups.Remove(key);
            }
        }
    }

    public bool IsCurrent(string owner, string session, Guid turn)
    {
        lock (_lock)
        {
            Prune();
            return turn != Guid.Empty && _turns.TryGetValue((owner, session), out var current) &&
                current.Turn == turn && current.Proposal is null &&
                (!_groups.TryGetValue((owner, session), out var group) || group.Sealed is null);
        }
    }

    public bool TryClaimAuto(string owner, string session, Guid turn)
    {
        lock (_lock)
        {
            Prune();
            var key = (owner, session);
            if (turn == Guid.Empty || !_turns.TryGetValue(key, out var current) ||
                current.Turn != turn || current.Proposal is not null || _groups.ContainsKey(key))
            {
                return false;
            }

            _turns.Remove(key);
            return true;
        }
    }

    public bool TryPropose(AgentWriteProposal proposal, bool bulk = false)
    {
        lock (_lock)
        {
            Prune();
            var key = (proposal.Owner, proposal.Approval.SessionId);
            if (!_turns.TryGetValue(key, out var turn) || turn.Turn != proposal.TurnId || turn.Proposal is not null)
            {
                return false;
            }

            if (bulk)
            {
                if (!_groups.TryGetValue(key, out var group))
                {
                    group = ([], null);
                    _groups[key] = group;
                    _turns[key] = (turn.Turn, proposal.Approval.ExpiresAt, null);
                }

                if (group.Sealed is not null || group.Items.Count >= GroupLimit ||
                    group.Items.Any(item => item.OperationKey == proposal.OperationKey &&
                        item.SubAreaKey == proposal.SubAreaKey && item.CapabilityKey == proposal.CapabilityKey &&
                        item.Arguments.GetRawText() == proposal.Arguments.GetRawText()))
                {
                    return false;
                }

                group.Items.Add(proposal);
                return true;
            }

            if (_groups.ContainsKey(key))
            {
                return false;
            }

            _turns[key] = (turn.Turn, proposal.Approval.ExpiresAt, proposal);
            return true;
        }
    }

    public AgentWriteProposal? Get(string owner, string session, Guid turn)
    {
        lock (_lock)
        {
            Prune();
            return _turns.TryGetValue((owner, session), out var current) && current.Turn == turn
                ? current.Proposal
                : null;
        }
    }

    public AgentWriteProposal? Take(string owner, string session, string approvalId)
    {
        lock (_lock)
        {
            Prune();
            var key = (owner, session);
            if (!_turns.TryGetValue(key, out var turn) || turn.Proposal is not { } proposal ||
                !string.Equals(approvalId, proposal.Approval.Id, StringComparison.Ordinal))
            {
                return null;
            }

            _turns.Remove(key);
            return proposal;
        }
    }

    public AgentWriteApprovalGroup? Seal(string owner, string session, Guid turn)
    {
        lock (_lock)
        {
            Prune();
            var key = (owner, session);
            if (!_turns.TryGetValue(key, out var state) || state.Turn != turn ||
                !_groups.TryGetValue(key, out var group) || group.Items.Count == 0)
            {
                return null;
            }

            if (group.Sealed is null)
            {
                var snapshot = new AgentWriteApprovalGroup(Guid.NewGuid().ToString("N"), session,
                    Array.AsReadOnly(group.Items.Select(item => item.Approval).ToArray()));
                _groups[key] = (group.Items, snapshot);
                return snapshot;
            }

            return group.Sealed;
        }
    }

    public IReadOnlyList<AgentWriteProposal>? TakeGroup(string owner, string session, string id, IReadOnlyList<string> itemIds)
    {
        lock (_lock)
        {
            Prune();
            var key = (owner, session);
            if (!_groups.TryGetValue(key, out var group) || group.Sealed is not { } snapshot ||
                !string.Equals(snapshot.Id, id, StringComparison.Ordinal) || itemIds.Count != snapshot.Items.Count ||
                !snapshot.Items.Select(item => item.Id).ToHashSet(StringComparer.Ordinal).SetEquals(itemIds))
            {
                return null;
            }

            _groups.Remove(key);
            _turns.Remove(key);
            return group.Items.ToArray();
        }
    }

    private void Prune()
    {
        var now = clock.GetUtcNow();
        foreach (var key in _turns.Where(pair => pair.Value.Expires <= now).Select(pair => pair.Key).ToArray())
        {
            _turns.Remove(key);
            _groups.Remove(key);
        }
    }
}
