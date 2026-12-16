using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Savings.Context;
using KMLabs.ZakaInsights.DTOs.Savings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class SavingsWriteToolTests
{
    [Test]
    public void Writes_HaveExactPermissionsAndRequireManualConfirmation()
    {
        using var test = new Fixture();
        var writes = test.Tools.Where(tool => tool.Kind == AgentPermissionKind.Write).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(writes, Has.Length.EqualTo(6));
            Assert.That(writes.Select(tool => tool.OperationKey), Is.Unique);
            Assert.That(writes.All(tool => tool.SubAreaKey == SavingsCapability.Goals), Is.True);
            Assert.That(writes.All(tool => tool.WriteContract is { AllowsAutoApproval: false }), Is.True);
        });
    }

    [Test]
    public async Task Allocate_PreviewsExactAmountWithoutPersistingOrRevealingAccount()
    {
        using var test = new Fixture();
        test.Service.GetGoalsForApprovalAsync(Arg.Any<CancellationToken>()).Returns(new[] { Goal(100m, true) });
        var plan = await test.Find(SavingsCapability.Operations.CommitAllocation)
            .PrepareAsync(Args(new ChatSavingsAllocationRequest(11, 17, 40m)), CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(plan?.ManualOnly, Is.True);
            Assert.That(plan?.Target, Is.EqualTo("September (#17)"));
            Assert.That(string.Join(" ", plan?.Changes ?? []), Does.Contain("R40.00").And.Not.Contain("123456789"));
        });
        await test.Service.DidNotReceive().GetGoalsAsync(Arg.Any<CancellationToken>());
        await test.Service.DidNotReceive().CommitApprovedAllocationAsync(Arg.Any<int>(), Arg.Any<SavingsTargetAllocation>(),
            Arg.Any<CancellationToken>());
    }

    [TestCase(99, 17, 40, false)]
    [TestCase(11, 99, 40, false)]
    [TestCase(11, 17, 101, false)]
    public async Task Allocate_DeniesUnknownReferencesAndOverBudget(int goalId, int targetId, int amount, bool autoCommit)
    {
        using var test = new Fixture();
        test.Service.GetGoalsForApprovalAsync(Arg.Any<CancellationToken>()).Returns(new[] { Goal(100m, autoCommit) });
        var plan = await test.Find(SavingsCapability.Operations.CommitAllocation)
            .PrepareAsync(Args(new ChatSavingsAllocationRequest(goalId, targetId, amount)), CancellationToken.None);
        Assert.That(plan, Is.Null);
    }

    [Test]
    public async Task DeleteTarget_ExplainsAllocationLossAndRejectsOtherAccounts()
    {
        using var test = new Fixture();
        test.Service.GetGoalsForApprovalAsync(Arg.Any<CancellationToken>()).Returns(new[] { Goal(100m, false) });
        var writer = test.Find(SavingsCapability.Operations.DeleteTarget);
        var plan = await writer.PrepareAsync(new AIFunctionArguments { ["targetId"] = 17 }, CancellationToken.None);
        Assert.That(string.Join(" ", plan?.Changes ?? []), Does.Contain("its allocation lines are removed"));
        Assert.That(await writer.PrepareAsync(new AIFunctionArguments { ["targetId"] = 99 }, CancellationToken.None), Is.Null);
        await test.Service.DidNotReceive().DeleteTargetAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    private static SavingsGoal Goal(decimal available, bool autoCommit) =>
        new(11, "123456789", "Savings", "Emergency", "In progress", 1000m, 50m, 0m, null, available, autoCommit,
            new DateTime(2026, 9, 1), null, new DateTime(2026, 9, 1), DateTime.UtcNow.Date.AddDays(10),
            [new(17, 11, "123456789", "Savings", "September", 150m, 50m, new DateTime(2026, 9, 1), new DateTime(2026, 9, 30))]);

    private static AIFunctionArguments Args(object request) => new() { ["request"] = request };

    private sealed class Fixture : IDisposable
    {
        private readonly SavingsDbContext _database =
            new(new DbContextOptionsBuilder<SavingsDbContext>().Options, new PlaintextTestDataEncryptor());

        public Fixture()
        {
            Tools = new SavingsToolProvider(Service, _database).GetTools();
        }

        public ISavingsService Service { get; } = Substitute.For<ISavingsService>();
        public IReadOnlyList<AgentTool> Tools { get; }
        public AgentWriteContract Find(string key) => Tools.Single(tool => tool.OperationKey == key).WriteContract!;
        public void Dispose() => _database.Dispose();
    }
}
