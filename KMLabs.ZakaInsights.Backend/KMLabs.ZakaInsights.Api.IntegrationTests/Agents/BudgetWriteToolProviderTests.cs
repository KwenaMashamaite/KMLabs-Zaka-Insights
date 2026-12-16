using System.Text.Json;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Budgets.Context;
using KMLabs.ZakaInsights.DTOs.Budgets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class BudgetWriteToolProviderTests
{
    private static readonly DateTime BudgetMonth = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    [Test]
    public void GetTools_ExposesFiveIndependentlyPermissionedManualWriteOperations()
    {
        using var db = CreateContext();
        var provider = new BudgetToolProvider(Substitute.For<IBudgetService>(), Substitute.For<IBudgetWriteSnapshotReader>(), db);
        var tools = provider.GetTools().Where(tool => tool.Kind == AgentPermissionKind.Write).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(tools.Select(tool => tool.OperationKey), Is.EquivalentTo(new[] {
                "createBudget", "updateBudget", "createItem", "updateItem", "deleteItem" }));
            Assert.That(tools.All(tool => tool.Kind == AgentPermissionKind.Write && tool.WriteContract is { AllowsAutoApproval: false }), Is.True);
            Assert.That(tools.Any(tool => tool.Function.Name.Contains("Finalize", StringComparison.Ordinal)), Is.False);
        });
    }

    [Test]
    public void ParentWriteGrantCannotEnableBudgetOperationsWithoutExactOptIn()
    {
        var parents = new Dictionary<(string, string), (bool, bool)> { [("budgets", "items")] = (true, true) };
        var defaultGrants = new AgentPermissionSet(parents);
        var specific = new AgentPermissionSet(parents,
            new Dictionary<(string, string, string), bool> { [("budgets", "items", "createItem")] = true });
        Assert.Multiple(() =>
        {
            Assert.That(defaultGrants.Allows("budgets", "items", "createItem", AgentPermissionKind.Write), Is.False);
            Assert.That(specific.Allows("budgets", "items", "createItem", AgentPermissionKind.Write), Is.True);
            Assert.That(specific.Allows("budgets", "items", "deleteItem", AgentPermissionKind.Write), Is.False);
        });
    }

    [Test]
    public async Task Prepare_CreateVerifiedPlanDoesNotChangeData_CommitUsesExactApprovedMonth()
    {
        using var db = CreateContext();
        var budgets = Substitute.For<IBudgetService>();
        var snapshots = Substitute.For<IBudgetWriteSnapshotReader>();
        snapshots.ReadBudgetsForApprovalAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<Budget>());
        budgets.GetBudgetPeriodProposalAsync(BudgetMonth, Arg.Any<CancellationToken>())
            .Returns(new BudgetPeriodProposal(BudgetMonth, 3000m));
        budgets.CreateBudgetAsync(Arg.Any<CreateBudgetRequest>(), Arg.Any<CancellationToken>())
            .Returns(new[] { Period(7) });
        var tool = new BudgetToolProvider(budgets, snapshots, db).GetTools().Single(item => item.OperationKey == "createBudget");
        var args = Request(new BudgetChatPeriodRequest(BudgetMonth, 1234.50m, 25));
        var proposal = await tool.WriteContract!.PrepareAsync(args, CancellationToken.None);

        Assert.That(proposal?.ManualOnly, Is.True);
        Assert.That(proposal?.Changes, Does.Contain("Total: R1,234.50"));
        await budgets.DidNotReceive().CreateBudgetAsync(Arg.Any<CreateBudgetRequest>(), Arg.Any<CancellationToken>());
        Assert.That(await tool.WriteContract.CommitAsync(args, proposal!.StateToken, CancellationToken.None), Is.True);
        await budgets.Received(1).CreateBudgetAsync(new CreateBudgetRequest(1234.50m, 25, BudgetMonth, BudgetMonth, true), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Prepare_AnOccupiedMonthOrFinalizedTargetIsNotOffered()
    {
        using var db = CreateContext();
        var budgets = Substitute.For<IBudgetService>();
        var snapshots = Substitute.For<IBudgetWriteSnapshotReader>();
        snapshots.ReadBudgetsForApprovalAsync(Arg.Any<CancellationToken>()).Returns(new[] { Period(7) with { IsFinalized = true } });
        var tools = new BudgetToolProvider(budgets, snapshots, db).GetTools();
        var create = tools.Single(item => item.OperationKey == "createBudget").WriteContract!;
        var update = tools.Single(item => item.OperationKey == "updateBudget").WriteContract!;
        Assert.That(await create.PrepareAsync(Request(new BudgetChatPeriodRequest(BudgetMonth, 50m, 20)), CancellationToken.None), Is.Null);
        Assert.That(await update.PrepareAsync(Request(new BudgetChatPeriodEditRequest(7, 50m)), CancellationToken.None), Is.Null);
        await budgets.DidNotReceive().UpdateBudgetAsync(Arg.Any<int>(), Arg.Any<UpdateBudgetRequest>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Commit_CreatedPeriodAfterPreviewRejectsInsteadOfOverwriting()
    {
        using var db = CreateContext();
        var budgets = Substitute.For<IBudgetService>();
        var snapshots = Substitute.For<IBudgetWriteSnapshotReader>();
        snapshots.ReadBudgetsForApprovalAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<Budget>());
        budgets.GetBudgetPeriodProposalAsync(BudgetMonth, Arg.Any<CancellationToken>()).Returns(new BudgetPeriodProposal(BudgetMonth, 3000m));
        var tool = new BudgetToolProvider(budgets, snapshots, db).GetTools().Single(item => item.OperationKey == "createBudget").WriteContract!;
        var args = Request(new BudgetChatPeriodRequest(BudgetMonth, 333m, 25));
        var proposal = await tool.PrepareAsync(args, CancellationToken.None);
        snapshots.ReadBudgetsForApprovalAsync(Arg.Any<CancellationToken>()).Returns(new[] { Period(7) });

        Assert.That(await tool.CommitAsync(args, proposal!.StateToken, CancellationToken.None), Is.False);
        await budgets.DidNotReceive().CreateBudgetAsync(Arg.Any<CreateBudgetRequest>(), Arg.Any<CancellationToken>());
    }

    private static AIFunctionArguments Request<T>(T value)
    {
        return new AIFunctionArguments { ["request"] = JsonSerializer.SerializeToElement(value, JsonSerializerOptions.Web) };
    }

    private static Budget Period(int id)
    {
        return new Budget(id, 1000m, 25, BudgetMonth, BudgetMonth, true, false, BudgetMonth, BudgetMonth,
            BudgetMonth.AddMonths(1).AddDays(-1), 0, 1000m, 0);
    }

    private static BudgetsDbContext CreateContext()
    {
        return new BudgetsDbContext(new DbContextOptionsBuilder<BudgetsDbContext>().Options, new PlaintextTestDataEncryptor());
    }
}
