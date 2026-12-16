using System.Text.Json;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Financial;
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
        var provider = new TransactionsToolProvider(Substitute.For<IFinancialDataService>());
        var tools = provider.GetTools().Where(tool => tool.Kind == AgentPermissionKind.Write).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(tools, Has.Length.EqualTo(8));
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
        var financial = Substitute.For<IFinancialDataService>();
        financial.QueryTransactionsAsync("Capitec", Arg.Any<ZInTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns(new ZInTransactionQueryResult([Record(12)], []));
        var tool = new TransactionsToolProvider(financial).GetTools()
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
        var financial = Substitute.For<IFinancialDataService>();
        financial.QueryTransactionsAsync("Capitec", Arg.Any<ZInTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns(new ZInTransactionQueryResult([Record(12)], []));
        var tool = new TransactionsToolProvider(financial).GetTools()
            .Single(item => item.OperationKey == "createSplit").WriteContract!;
        var args = Input(new TransactionChatSplitRequest(new("Capitec", id, new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc)),
            [new("First", 50m, "Category"), new("Second", second, "Category")]));
        Assert.That(await tool.PrepareAsync(args, CancellationToken.None), Is.Null);
        await financial.DidNotReceive().SaveTransactionSplitAsync(Arg.Any<string>(), Arg.Any<int>(),
            Arg.Any<SaveZInTransactionSplitRequest>(), Arg.Any<CancellationToken>());
    }

    [TestCase("Capitec")]
    [TestCase("Discovery")]
    public async Task SetDescription_RechecksInsideProviderTransactionAndReturnsExactDestination(string provider)
    {
        var financial = Substitute.For<IFinancialDataService>();
        var original = Record(12) with { Provider = provider };
        var saved = original with { Description = "Household", DescriptionOverride = "Household" };
        var inTransaction = false;
        financial.QueryTransactionsAsync(provider, Arg.Any<ZInTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns(new ZInTransactionQueryResult([original], []));
        financial.InBankWriteTransactionAsync(provider.ToLowerInvariant(),
                Arg.Any<Func<CancellationToken, Task<AgentWriteCompletion>>>(),
                Arg.Any<Func<AgentWriteCompletion, bool>>(), Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                inTransaction = true;
                try
                {
                    var result = await call.Arg<Func<CancellationToken, Task<AgentWriteCompletion>>>()(
                        call.Arg<CancellationToken>());
                    Assert.That(call.Arg<Func<AgentWriteCompletion, bool>>()(result), Is.EqualTo(result.Applied));
                    return result;
                }
                finally
                {
                    inTransaction = false;
                }
            });
        financial.UpdateTransactionDescriptionOverrideAsync(provider, 12,
                new UpdateZInTransactionDescriptionOverrideRequest("Household", false), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                Assert.That(inTransaction, Is.True);
                return Task.FromResult(saved);
            });

        var contract = new TransactionsToolProvider(financial).GetTools()
            .Single(tool => tool.OperationKey == "setDescription").WriteContract!;
        var arguments = Input(new TransactionChatValueEdit(new(provider, 12, Day), "Household"));
        var preview = await contract.PrepareAsync(arguments, CancellationToken.None);
        Assert.That(preview, Is.Not.Null);

        financial.QueryTransactionsAsync(provider, Arg.Any<ZInTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns(new ZInTransactionQueryResult([original with { Description = "Changed" }], []));
        var stale = await contract.CommitWithRecordAsync!(arguments, preview!.StateToken, CancellationToken.None);
        Assert.That(stale.Applied, Is.False);
        Assert.That(stale.Destination, Is.Null);
        await financial.DidNotReceive().UpdateTransactionDescriptionOverrideAsync(
            Arg.Any<string>(), Arg.Any<int>(), Arg.Any<UpdateZInTransactionDescriptionOverrideRequest>(), Arg.Any<CancellationToken>());

        financial.QueryTransactionsAsync(provider, Arg.Any<ZInTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns(new ZInTransactionQueryResult([original], []));
        var result = await contract.CommitWithRecordAsync!(arguments, preview.StateToken, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(result.Applied, Is.True);
            Assert.That(result.Destination?.RecordId, Is.EqualTo(12));
            Assert.That(result.Destination?.Period, Is.EqualTo(DateOnly.FromDateTime(Day)));
            Assert.That(result.Destination?.Provider, Is.EqualTo(provider));
            Assert.That(result.Destination?.IsValid, Is.True);
        });
        await financial.Received(2).InBankWriteTransactionAsync(provider.ToLowerInvariant(),
            Arg.Any<Func<CancellationToken, Task<AgentWriteCompletion>>>(),
            Arg.Any<Func<AgentWriteCompletion, bool>>(), Arg.Any<CancellationToken>());
        await financial.Received(1).UpdateTransactionDescriptionOverrideAsync(provider, 12,
            new UpdateZInTransactionDescriptionOverrideRequest("Household", false), Arg.Any<CancellationToken>());
    }
    private static ZInTransaction Record(int id) =>
        new("Capitec", id, "private-account", Day, "Purchase", "Purchase", null, "Groceries", "Groceries",
            null, null, -100m, null, null, null, null);

    private static AIFunctionArguments Input<T>(T value) =>
        new() { ["request"] = JsonSerializer.SerializeToElement(value, JsonSerializerOptions.Web) };


}
