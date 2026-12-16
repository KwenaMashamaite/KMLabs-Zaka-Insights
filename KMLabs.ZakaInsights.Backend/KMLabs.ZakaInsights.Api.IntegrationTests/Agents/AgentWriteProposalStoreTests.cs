using System.Text.Json;
using KMLabs.ZakaInsights.Agents.Approvals;
using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.DTOs.Agent;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class AgentWriteProposalStoreTests
{
    [Test]
    public void Take_OnlyOriginalOwnerAndChatMayConsume_ExactlyOnce()
    {
        var clock = new TestClock();
        var store = new AgentWriteProposalStore(clock);
        var turn = store.Begin("owner", "chat");
        var proposal = Propose(clock, turn);
        Assert.That(store.TryPropose(proposal), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(store.Take("other", "chat", "proposal"), Is.Null);
            Assert.That(store.Take("owner", "other-chat", "proposal"), Is.Null);
            Assert.That(store.Take("owner", "chat", "other-proposal"), Is.Null);
        });

        Assert.That(store.Take("owner", "chat", "proposal"), Is.SameAs(proposal));
        Assert.That(store.Take("owner", "chat", "proposal"), Is.Null);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Take_ExpiredOrSupersededProposalDoesNotApply(bool expire)
    {
        var clock = new TestClock();
        var store = new AgentWriteProposalStore(clock);
        var turn = store.Begin("owner", "chat");
        var proposal = Propose(clock, turn);
        Assert.That(store.TryPropose(proposal), Is.True);

        if (expire)
        {
            clock.Now = clock.Now.AddMinutes(5);
        }
        else
        {
            store.Begin("owner", "chat");
        }

        Assert.That(store.Take("owner", "chat", "proposal"), Is.Null);
        Assert.That(store.TryPropose(proposal), Is.False);
    }

    [Test]
    public void ClaimAutomatic_TurnCannotBeExecutedTwiceOrReusedForAManualProposal()
    {
        var clock = new TestClock();
        var store = new AgentWriteProposalStore(clock);
        var turn = store.Begin("owner", "chat");

        Assert.That(store.TryClaimAuto("owner", "chat", turn), Is.True);
        Assert.That(store.TryClaimAuto("owner", "chat", turn), Is.False);
        Assert.That(store.TryPropose(Propose(clock, turn)), Is.False);
    }

    [Test]
    public async Task ConcurrentDecisions_CanReturnOnlyOneUsableProposal()
    {
        var clock = new TestClock();
        var store = new AgentWriteProposalStore(clock);
        var turn = store.Begin("owner", "chat");
        Assert.That(store.TryPropose(Propose(clock, turn)), Is.True);
        var decisions = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(_ => Task.Run(() => store.Take("owner", "chat", "proposal"))));
        Assert.That(decisions.Count(proposal => proposal is not null), Is.EqualTo(1));
    }

    [Test]
    public void BulkDecision_RejectsMixedOrIncompleteMembershipWithoutConsumingAnything()
    {
        var clock = new TestClock();
        var store = new AgentWriteProposalStore(clock);
        var turn = store.Begin("owner", "chat");
        var first = Propose(clock, turn);
        var second = first with
        {
            Approval = first.Approval with { Id = "second" },
            Arguments = JsonSerializer.SerializeToElement(new { name = "Different" })
        };
        Assert.That(store.TryPropose(first, bulk: true), Is.True);
        Assert.That(store.TryPropose(second, bulk: true), Is.True);
        var group = store.Seal("owner", "chat", turn)!;
        Assert.That(group.Items.Select(item => item.Id), Is.EqualTo(new[] { "proposal", "second" }));

        Assert.Multiple(() =>
        {
            Assert.That(store.Take("owner", "chat", "proposal"), Is.Null);
            Assert.That(store.TakeGroup("owner", "chat", group.Id, ["proposal"]), Is.Null);
            Assert.That(store.TakeGroup("owner", "chat", group.Id, ["proposal", "proposal"]), Is.Null);
            Assert.That(store.TakeGroup("owner", "chat", group.Id, ["proposal", "mixed"]), Is.Null);
            Assert.That(store.TakeGroup("other", "chat", group.Id, ["proposal", "second"]), Is.Null);
        });

        Assert.That(store.TakeGroup("owner", "chat", group.Id, ["second", "proposal"]), Is.EqualTo(new[] { first, second }));
        Assert.That(store.TakeGroup("owner", "chat", group.Id, ["proposal", "second"]), Is.Null);
    }

    [Test]
    public async Task BulkDecision_SealRejectsLateProposalsAndOnlyOneConcurrentDecisionWins()
    {
        var clock = new TestClock();
        var store = new AgentWriteProposalStore(clock);
        var turn = store.Begin("owner", "chat");
        var first = Propose(clock, turn);
        Assert.That(store.TryPropose(first, bulk: true), Is.True);
        var group = store.Seal("owner", "chat", turn)!;
        Assert.That(store.TryPropose(first with { Approval = first.Approval with { Id = "late" } }, bulk: true), Is.False);
        var decisions = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(_ => Task.Run(() => store.TakeGroup("owner", "chat", group.Id, ["proposal"]))));
        Assert.That(decisions.Count(items => items is not null), Is.EqualTo(1));
    }

    [Test]
    public void BulkDecision_NewerTurnSupersedesWholeGroup()
    {
        var clock = new TestClock();
        var store = new AgentWriteProposalStore(clock);
        var turn = store.Begin("owner", "chat");
        Assert.That(store.TryPropose(Propose(clock, turn), bulk: true), Is.True);
        var group = store.Seal("owner", "chat", turn)!;
        store.Begin("owner", "chat");
        Assert.That(store.TakeGroup("owner", "chat", group.Id, ["proposal"]), Is.Null);
    }

    private static AgentWriteProposal Propose(TestClock clock, Guid turn)
    {
        return new AgentWriteProposal("owner", turn,
            new AgentWriteApproval("proposal", "chat", "Edit example", "Test record", ["Name: Example"], clock.Now.AddMinutes(5)),
            "example", "records", "update", AgentMutationKind.Update, JsonSerializer.SerializeToElement(new { name = "Example" }),
            new AgentWritePlan("Test record", ["Name: Example"], "state-1"));
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
