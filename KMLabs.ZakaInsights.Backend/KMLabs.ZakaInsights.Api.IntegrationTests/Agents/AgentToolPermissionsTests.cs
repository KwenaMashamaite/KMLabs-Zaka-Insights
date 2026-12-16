using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Application.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class AgentToolPermissionsTests
{
    [Test]
    public void Grants_RequireMatchingKindKnownOperationAndParent()
    {
        var parents = new Dictionary<(string, string), (bool, bool)>
        {
            [(TransactionsCapability.Key, TransactionsCapability.Activity)] = (true, false)
        };
        var grants = new AgentPermissionSet(parents);
        parents[(TransactionsCapability.Key, TransactionsCapability.Activity)] = (false, false);
        Assert.Multiple(() =>
        {
            Assert.That(grants.Allows(TransactionsCapability.Key, TransactionsCapability.Activity, "list", AgentPermissionKind.Read), Is.True);
            Assert.That(grants.Allows(TransactionsCapability.Key, TransactionsCapability.Activity, "list", AgentPermissionKind.Write), Is.False);
            Assert.That(grants.Allows(TransactionsCapability.Key, TransactionsCapability.Activity, "unknown", AgentPermissionKind.Read), Is.False);
        });

        var child = new Dictionary<(string, string, string), bool> { [(TransactionsCapability.Key, TransactionsCapability.Activity, "list")] = true };
        Assert.That(new AgentPermissionSet(parents, child).Allows(TransactionsCapability.Key, TransactionsCapability.Activity, "list", AgentPermissionKind.Read), Is.False);
    }

    [Test]
    public void Grants_CompositeOperationRequiresItsSecondaryScope()
    {
        var grants = new AgentPermissionSet(new Dictionary<(string, string), (bool, bool)>
        {
            [(BudgetsCapability.Key, BudgetsCapability.Items)] = (true, false)
        });
        var composite = new AgentTool(BudgetsCapability.Items, "transactions", AgentPermissionKind.Read,
            AIFunctionFactory.Create(() => "never", "budget_transactions"),
            new AgentToolPermissionRequirement(TransactionsCapability.Key, TransactionsCapability.Activity, "list", AgentPermissionKind.Read));
        Assert.That(composite.IsAllowed(BudgetsCapability.Key, grants), Is.False);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Compose_DoesNotInvokeStaleToolAfterRevocationOrAccountChange(bool ownerChange)
    {
        const string owner = "account-1";
        var current = Substitute.For<IInteractiveAgentUserContext>();
        current.AuthenticatedUserId.Returns(owner);
        var permissions = Substitute.For<IAgentPermissionService>();
        var available = new AgentPermissionSet(new Dictionary<(string, string), (bool, bool)>
        {
            [(AccountsCapability.Key, AccountsCapability.Portfolio)] = (true, false)
        });
        permissions.GetPermissionSetAsync(owner, Arg.Any<CancellationToken>())
            .Returns(new AgentPermissionSet(new Dictionary<(string, string), (bool, bool)>()));
        var calls = 0;
        var provider = Substitute.For<IAgentToolProvider>();
        provider.CapabilityKey.Returns(AccountsCapability.Key);
        provider.GetTools().Returns(
        [
            new AgentTool(AccountsCapability.Portfolio, "list", AgentPermissionKind.Read, AIFunctionFactory.Create(() => ++calls, "list_accounts")),
            new AgentTool(AccountsCapability.Portfolio, "unregistered", AgentPermissionKind.Read, AIFunctionFactory.Create(() => ++calls, "unknown"))
        ]);
        var composer = new AgentToolComposer([provider], permissions, current, new FinancialChatActivity(),
            new FinancialToolOutcomeAdapter(new FinancialToolOutcomeTracker(), NullLogger<FinancialToolOutcomeAdapter>.Instance));
        var tools = composer.Compose(available, owner, out var canDelegate).OfType<AIFunction>().ToArray();
        Assert.That(tools.Select(tool => tool.Name), Is.EqualTo(new[] { "list_accounts" }));
        if (ownerChange)
        {
            current.AuthenticatedUserId.Returns("another-account");
        }
        Assert.That(await canDelegate(CancellationToken.None), Is.False);
        await tools.Single().InvokeAsync(new AIFunctionArguments());
        Assert.That(calls, Is.Zero);
    }
}
