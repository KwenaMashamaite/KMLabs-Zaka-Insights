using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class AgentToolPermissionsTests
{
    [Test]
    public async Task Compose_RevokedOrUnknownCapabilities_RemoveDeniedSchemasWithoutRemovingIndependentReads()
    {
        var (settings, _, permissions) = CreateScope();
        settings.GetDisabledFinancialToolScopesAsync(Arg.Any<CancellationToken>()).Returns("[\"transactions/activity\"]");
        var provider = Substitute.For<IAgentToolProvider>();
        provider.GetTools().Returns(
        [
            Tool("budgets/periods/list", "list_budget_periods"),
            Tool("budgets/items/transactions", "budget_transactions"),
            Tool("transactions/activity/list", "list_transactions"),
            Tool("accounts/portfolio/list", "write_account", AgentToolKind.Write),
            Tool("accounts/portfolio/unknown", "unknown_account_read"),
            new AgentTool("accounts/portfolio/list", AgentToolKind.Read,
                AIFunctionFactory.Create(() => "private", "filtered_composite"), "transactions/activity/list")
        ]);
        var composer = Composer(provider, permissions);

        var tools = composer.Compose(await permissions.ResolveAsync(CancellationToken.None), out var canDelegate);

        Assert.That(tools.OfType<AIFunction>().Select(function => function.Name), Is.EqualTo(new[] { "list_budget_periods" }));
        Assert.That(await canDelegate(CancellationToken.None), Is.True);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Compose_RevocationOrDifferentOwner_PreventsStaleDelegateAndUnderlyingRead(bool accountChanged)
    {
        var (settings, context, permissions) = CreateScope();
        var calls = 0;
        var provider = Substitute.For<IAgentToolProvider>();
        provider.GetTools().Returns(
        [
            new AgentTool("accounts/portfolio/list", AgentToolKind.Read,
                AIFunctionFactory.Create(() => ++calls, "list_accounts"))
        ]);
        var composer = Composer(provider, permissions);
        var granted = composer.Compose(await permissions.ResolveAsync(CancellationToken.None), out var canDelegate);
        Assert.That(granted, Has.Count.EqualTo(1));

        if (accountChanged)
        {
            context.AuthenticatedUserId.Returns("other-account");
        }
        else
        {
            settings.GetDisabledFinancialToolScopesAsync(Arg.Any<CancellationToken>()).Returns("[\"accounts\"]");
        }

        Assert.That(await canDelegate(CancellationToken.None), Is.False);
        await ((AIFunction)granted[0]).InvokeAsync(new AIFunctionArguments());
        Assert.That(calls, Is.Zero);
    }

    [Test]
    public async Task Compose_NoAllowedDescriptors_DoesNotExposeDelegation()
    {
        var (settings, _, permissions) = CreateScope();
        settings.GetDisabledFinancialToolScopesAsync(Arg.Any<CancellationToken>()).Returns("[\"accounts\"]");
        var provider = Substitute.For<IAgentToolProvider>();
        provider.GetTools().Returns([Tool("accounts/portfolio/list", "list_accounts")]);
        var functions = Composer(provider, permissions).Compose(await permissions.ResolveAsync(CancellationToken.None), out var canDelegate);
        Assert.That(functions, Is.Empty);
        Assert.That(await canDelegate(CancellationToken.None), Is.False);
    }

    [Test]
    public void Resolve_WithoutInteractiveUser_RejectsHeadlessExecution()
    {
        var (_, context, permissions) = CreateScope();
        context.AuthenticatedUserId.Returns((string?)null);
        Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await permissions.ResolveAsync(CancellationToken.None));
    }

    private static (IUserSettingsService Settings, IInteractiveAgentUserContext Context, AgentPermissionService Permissions) CreateScope()
    {
        var settings = Substitute.For<IUserSettingsService>();
        settings.GetDisabledFinancialToolScopesAsync(Arg.Any<CancellationToken>()).Returns((string?)null);
        var context = Substitute.For<IInteractiveAgentUserContext>();
        context.AuthenticatedUserId.Returns("account-1");
        return (settings, context, new AgentPermissionService(settings, context));
    }

    private static AgentToolComposer Composer(IAgentToolProvider provider, AgentPermissionService permissions)
    {
        return new AgentToolComposer([provider], permissions, new FinancialChatActivity(),
            new FinancialToolOutcomeAdapter(new FinancialToolOutcomeTracker(), NullLogger<FinancialToolOutcomeAdapter>.Instance));
    }

    private static AgentTool Tool(string key, string function, AgentToolKind kind = AgentToolKind.Read)
    {
        return new AgentTool(key, kind, AIFunctionFactory.Create(() => "result", function));
    }
}
