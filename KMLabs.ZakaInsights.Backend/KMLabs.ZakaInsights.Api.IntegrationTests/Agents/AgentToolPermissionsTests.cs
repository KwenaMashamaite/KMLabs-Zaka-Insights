using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DTOs.Settings;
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
        settings.GetFinancialToolPermissionPreferencesAsync(Arg.Any<CancellationToken>()).Returns("[\"transactions/activity\"]");
        var provider = Substitute.For<IAgentToolProvider>();
        provider.GetTools().Returns(
        [
            Tool("budgets/periods/list", "list_budget_periods"),
            Tool("budgets/items/transactions", "budget_transactions"),
            Tool("transactions/activity/list", "list_transactions"),
            Tool("accounts/portfolio/list", "write_account", AgentToolKind.Update),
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
            settings.GetFinancialToolPermissionPreferencesAsync(Arg.Any<CancellationToken>()).Returns("[\"accounts\"]");
        }

        Assert.That(await canDelegate(CancellationToken.None), Is.False);
        await ((AIFunction)granted[0]).InvokeAsync(new AIFunctionArguments());
        Assert.That(calls, Is.Zero);
    }

    [Test]
    public async Task Compose_NoAllowedDescriptors_DoesNotExposeDelegation()
    {
        var (settings, _, permissions) = CreateScope();
        settings.GetFinancialToolPermissionPreferencesAsync(Arg.Any<CancellationToken>()).Returns("[\"accounts\"]");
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

    [Test]
    public async Task Resolve_DeniesAllSupportedWritesUntilExactOptInAndHonorsAParentDeny()
    {
        var catalog = new AgentCapabilityCatalog(
        [
            new("example/records/list", "example", "Example", "example/records", "Records", "List", false),
            new("example/records/create", "example", "Example", "example/records", "Records", "Create", false, "create"),
            new("example/records/update", "example", "Example", "example/records", "Records", "Update", false, "update"),
            new("example/records/delete", "example", "Example", "example/records", "Records", "Delete", false, "delete")
        ]);
        var (settings, _, service) = CreateScope(catalog);
        var defaults = await service.ResolveAsync(CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(defaults.Allows("example/records/list"), Is.True);
            Assert.That(defaults.Allows("example/records/create"), Is.False);
            Assert.That(defaults.Allows("example/records/update"), Is.False);
            Assert.That(defaults.Allows("example/records/delete"), Is.False);
        });

        settings.GetFinancialToolPermissionPreferencesAsync(Arg.Any<CancellationToken>())
            .Returns("""{"DisabledScopes":[],"EnabledWriteOperations":["example/records/update"]}""");
        var selected = await service.ResolveAsync(CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(selected.Allows(Tool("example/records/update", "correct_kind", AgentToolKind.Update)), Is.True);
            Assert.That(selected.Allows(Tool("example/records/update", "wrong_kind", AgentToolKind.Delete)), Is.False);
            Assert.That(selected.Allows("example/records/create"), Is.False);
            Assert.That(selected.Allows("example/records/delete"), Is.False);
        });

        settings.GetFinancialToolPermissionPreferencesAsync(Arg.Any<CancellationToken>())
            .Returns("""{"DisabledScopes":["example/records"],"EnabledWriteOperations":["example/records/update"]}""");
        Assert.That((await service.ResolveAsync(CancellationToken.None)).Allows("example/records/update"), Is.False);
    }

    [Test]
    public async Task Compose_WriteRequiresRegisteredApprovalEvenWhenUserOptedIn()
    {
        var catalog = new AgentCapabilityCatalog(
        [
            new("example/records/create", "example", "Example", "example/records", "Records", "Create", false, "create")
        ]);
        var (settings, _, permissions) = CreateScope(catalog);
        settings.GetFinancialToolPermissionPreferencesAsync(Arg.Any<CancellationToken>())
            .Returns("""{"DisabledScopes":[],"EnabledWriteOperations":["example/records/create"]}""");
        var calls = 0;
        var provider = Substitute.For<IAgentToolProvider>();
        provider.GetTools().Returns(
        [
            new AgentTool("example/records/create", AgentToolKind.Create,
                AIFunctionFactory.Create(() => ++calls, "create_record"))
        ]);
        var granted = await permissions.ResolveAsync(CancellationToken.None);
        var blocked = Composer(provider, permissions).Compose(granted, out var canDelegate);
        Assert.That(blocked, Is.Empty);
        Assert.That(await canDelegate(CancellationToken.None), Is.False);

        var gate = Substitute.For<IAgentWriteApprovalGate>();
        gate.IsAvailable.Returns(true);
        gate.IsExecutionApprovedAsync(Arg.Any<AgentTool>(), Arg.Any<AIFunctionArguments>(), Arg.Any<CancellationToken>())
            .Returns(false, true);
        var tools = Composer(provider, permissions, gate).Compose(granted, out _);
        var tool = (AIFunction)tools.Single();
        await tool.InvokeAsync(new AIFunctionArguments());
        Assert.That(calls, Is.Zero);
        await tool.InvokeAsync(new AIFunctionArguments());
        Assert.That(calls, Is.EqualTo(1));
    }

    [Test]
    public async Task Update_RejectsReadKeysAndUnregisteredWriteKeys()
    {
        var (settings, _, service) = CreateScope();
        Assert.That(await service.TryUpdateAsync([], ["accounts/portfolio/list"], CancellationToken.None), Is.Null);
        Assert.That(await service.TryUpdateAsync([], ["accounts/portfolio/delete"], CancellationToken.None), Is.Null);
        await settings.DidNotReceive()
            .UpdateFinancialToolPermissionPreferencesAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    private static (IUserSettingsService Settings, IInteractiveAgentUserContext Context, AgentPermissionService Permissions) CreateScope(AgentCapabilityCatalog? catalog = null)
    {
        var settings = Substitute.For<IUserSettingsService>();
        settings.GetFinancialToolPermissionPreferencesAsync(Arg.Any<CancellationToken>()).Returns((string?)null);
        var context = Substitute.For<IInteractiveAgentUserContext>();
        context.AuthenticatedUserId.Returns("account-1");
        return (settings, context, new AgentPermissionService(settings, context, catalog ?? new AgentCapabilityCatalog()));
    }

    private static AgentToolComposer Composer(IAgentToolProvider provider, AgentPermissionService permissions, IAgentWriteApprovalGate? gate = null)
    {
        return new AgentToolComposer([provider], permissions, new FinancialChatActivity(),
            new FinancialToolOutcomeAdapter(new FinancialToolOutcomeTracker(), NullLogger<FinancialToolOutcomeAdapter>.Instance), gate is null ? [] : [gate]);
    }

    private static AgentTool Tool(string key, string function, AgentToolKind kind = AgentToolKind.Read)
    {
        return new AgentTool(key, kind, AIFunctionFactory.Create(() => "result", function));
    }
}
