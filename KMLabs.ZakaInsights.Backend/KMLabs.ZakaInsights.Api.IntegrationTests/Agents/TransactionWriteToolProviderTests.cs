using System.Text.Json;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Transfers.Context;
using KMLabs.ZakaInsights.DTOs.Financial;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class TransactionWriteToolProviderTests
{
    private static readonly DateTime Day = new(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc);

    [Test]
    public void Tools_AreIndependentlyPermissionedAndDoNotExposeImportedDeletion()
    {
        using var capitec = Capitec();
        using var discovery = Discovery();
        using var transfers = new TransfersDbContext(new DbContextOptionsBuilder<TransfersDbContext>().Options, new PlaintextTestDataEncryptor());
        var provider = new FinancialDataToolProvider(Substitute.For<IFinancialDataService>(), capitec, discovery, transfers);
        var tools = provider.GetTools().Where(tool => tool.Kind == AgentPermissionKind.Write).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(tools, Has.Length.EqualTo(14));
            Assert.That(tools.Select(tool => tool.OperationKey), Is.Unique);
            Assert.That(tools.All(tool => tool.Kind == AgentPermissionKind.Write &&
                tool.WriteContract is { AllowsAutoApproval: false }), Is.True);
            Assert.That(tools.Single(tool => tool.OperationKey == "revertSplit").WriteContract!.MutationKind,
                Is.EqualTo(AgentMutationKind.Delete));
        });
    }

    [Test]
    public async Task Preview_ExactOwnedTransactionAndBalancedSplit_DoNotWrite()
    {
        using var capitec = Capitec();
        using var discovery = Discovery();
        using var transfers = new TransfersDbContext(new DbContextOptionsBuilder<TransfersDbContext>().Options, new PlaintextTestDataEncryptor());
        var financial = Substitute.For<IFinancialDataService>();
        financial.QueryTransactionsAsync("Capitec", Arg.Any<ZInTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns(new ZInTransactionQueryResult([Record(12)], []));
        var tool = new FinancialDataToolProvider(financial, capitec, discovery, transfers).GetTools()
            .Single(item => item.OperationKey == "createSplit").WriteContract!;
        var request = new TransactionChatSplitRequest(new("capitec", 12, Day),
            [new("Food", 55m, "Groceries"), new("Fuel", 45m, "Transport")]);
        var preview = await tool.PrepareAsync(Input(request), CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(preview?.ManualOnly, Is.True);
            Assert.That(preview?.Target, Does.Contain("#12"));
            Assert.That(preview?.Target, Does.Not.Contain("private-account"));
            Assert.That(preview?.Changes, Does.Contain("Food · R55.00 · Groceries"));
        });
        await financial.DidNotReceive().SaveTransactionSplitAsync(Arg.Any<string>(), Arg.Any<int>(),
            Arg.Any<SaveZInTransactionSplitRequest>(), Arg.Any<CancellationToken>());
        await financial.Received(1).QueryTransactionsAsync("Capitec",
            Arg.Is<ZInTransactionFilter>(filter => filter.FromDate == Day && filter.ToDate == Day), Arg.Any<CancellationToken>());
    }

    [TestCase(12, 2026, 12, 4, 50)]
    [TestCase(99, 2026, 12, 3, 50)]
    [TestCase(12, 2026, 12, 3, 40)]
    public async Task Preview_WrongDayDifferentIdOrUnbalancedSplit_IsDenied(int id, int year, int month, int day, decimal second)
    {
        using var capitec = Capitec();
        using var discovery = Discovery();
        using var transfers = new TransfersDbContext(new DbContextOptionsBuilder<TransfersDbContext>().Options, new PlaintextTestDataEncryptor());
        var financial = Substitute.For<IFinancialDataService>();
        financial.QueryTransactionsAsync("Capitec", Arg.Any<ZInTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns(new ZInTransactionQueryResult([Record(12)], []));
        var tool = new FinancialDataToolProvider(financial, capitec, discovery, transfers).GetTools()
            .Single(item => item.OperationKey == "createSplit").WriteContract!;
        var args = Input(new TransactionChatSplitRequest(new("Capitec", id, new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc)),
            [new("First", 50m, "Category"), new("Second", second, "Category")]));
        Assert.That(await tool.PrepareAsync(args, CancellationToken.None), Is.Null);
        await financial.DidNotReceive().SaveTransactionSplitAsync(Arg.Any<string>(), Arg.Any<int>(),
            Arg.Any<SaveZInTransactionSplitRequest>(), Arg.Any<CancellationToken>());
    }

    private static ZInTransaction Record(int id) =>
        new("Capitec", id, "private-account", Day, "Purchase", "Purchase", null, "Groceries", "Groceries",
            null, null, -100m, null, null, null, null);

    private static AIFunctionArguments Input<T>(T value) =>
        new() { ["request"] = JsonSerializer.SerializeToElement(value, JsonSerializerOptions.Web) };

    private static CapitecBankDbContext Capitec() =>
        new(new DbContextOptionsBuilder<CapitecBankDbContext>().Options, new PlaintextTestDataEncryptor());

    private static DiscoveryBankDbContext Discovery() =>
        new(new DbContextOptionsBuilder<DiscoveryBankDbContext>().Options, new PlaintextTestDataEncryptor());
}
