namespace KMLabs.ZakaInsights.Agents.Approvals;

/// <summary>Bounded, process-local, single-use proposals. A restart or missing instance fails closed.</summary>
internal sealed class AgentWriteProposalStore(TimeProvider clock)
{
    private const int Capacity = 256;
    private readonly object _lock = new();
    private readonly Dictionary<(string Owner, string Session), (Guid Turn, DateTimeOffset Expires, AgentWriteProposal? Proposal)> _turns = new();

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
            _turns[key] = (turn, clock.GetUtcNow().AddMinutes(5), null);
            return turn;
        }
    }

    public bool IsCurrent(string owner, string session, Guid turn)
    {
        lock (_lock)
        {
            Prune();
            return turn != Guid.Empty && _turns.TryGetValue((owner, session), out var current) &&
                current.Turn == turn && current.Proposal is null;
        }
    }

    public bool TryClaimAuto(string owner, string session, Guid turn)
    {
        lock (_lock)
        {
            Prune();
            var key = (owner, session);
            if (turn == Guid.Empty || !_turns.TryGetValue(key, out var current) ||
                current.Turn != turn || current.Proposal is not null)
            {
                return false;
            }

            _turns.Remove(key);
            return true;
        }
    }

    public bool TryPropose(AgentWriteProposal proposal)
    {
        lock (_lock)
        {
            Prune();
            var key = (proposal.Owner, proposal.Approval.SessionId);
            if (!_turns.TryGetValue(key, out var turn) || turn.Turn != proposal.TurnId || turn.Proposal is not null)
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

    private void Prune()
    {
        var now = clock.GetUtcNow();
        foreach (var key in _turns.Where(pair => pair.Value.Expires <= now).Select(pair => pair.Key).ToArray())
        {
            _turns.Remove(key);
        }
    }
}
