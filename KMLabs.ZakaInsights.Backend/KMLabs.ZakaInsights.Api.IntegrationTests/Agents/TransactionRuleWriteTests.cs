using System.Text.Json;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Transfers.Context;
using KMLabs.ZakaInsights.Domain.Financial;
using KMLabs.ZakaInsights.DTOs.Financial;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class TransactionRuleWriteTests
{
    private static readonly DateTime Day = new(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc);

    [Test]
    public async Task CreateTransferRule_ProposesTwoOwnedExamplesAndNeverMovesMoney()
    {
        var service = Substitute.For<IFinancialDataService>();
        service.QueryTransactionsAsync("Capitec", Arg.Any<ZInTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns(new ZInTransactionQueryResult([Record("Capitec", 5, "hidden-one", null, -50m)], []));
        service.QueryTransactionsAsync("Discovery", Arg.Any<ZInTransactionFilter>(), Arg.Any<CancellationToken>())
            .Returns(new ZInTransactionQueryResult([Record("Discovery", 6, "hidden-two", 50m, null)], []));
        using var fixture = new Contexts(service);
        var args = Request(new ChatTransferRuleWriteRequest("Savings match", new("Capitec", 5, Day), new("Discovery", 6, Day)));
        var preview = await fixture.Find("createTransferRule").PrepareAsync(args, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(preview?.ManualOnly, Is.True);
            Assert.That(preview?.Changes, Does.Contain("Apply to future transactions only. Bank records and funds are not changed."));
            Assert.That(string.Join(" ", preview?.Changes ?? []), Does.Not.Contain("hidden-"));
        });
        await service.DidNotReceive().CreateTransferRuleAsync(Arg.Any<SaveZInTransferRuleRequest>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task DeleteTransferRule_RetroactiveOrWrongOwnerSelectionIsNotOffered()
    {
        var service = Substitute.For<IFinancialDataService>();
        service.GetTransferRulesAsync(Arg.Any<CancellationToken>()).Returns(new[]
        {
            new ZInTransferRule(2, "Old", TransferRuleType.CrossBank, "Capitec", "one", "out", "transfer",
                "Discovery", "two", "in", "transfer", true, true, Day, Day)
        });
        using var fixture = new Contexts(service);
        var tool = fixture.Find("deleteTransferRule");
        Assert.That(await tool.PrepareAsync(Request(new ChatTransferRuleTarget(2)), CancellationToken.None), Is.Null);
        Assert.That(await tool.PrepareAsync(Request(new ChatTransferRuleTarget(9)), CancellationToken.None), Is.Null);
        await service.DidNotReceive().DeleteTransferRuleAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GlobalNameRuleCannotBeUpdatedOrDeletedFromChat()
    {
        var service = Substitute.For<IFinancialDataService>();
        service.GetTransactionNameRulesAsync(Arg.Any<CancellationToken>()).Returns(new[]
        {
            new ZInTransactionNameRule("Capitec", 9, null, "Old name", "description", true, Day)
        });
        var target = new ChatProviderRuleTarget("Capitec", 9);
        using var fixture = new Contexts(service);
        Assert.That(await fixture.Find("updateNameRule").PrepareAsync(
            Request(new ChatNameRuleEditRequest(target, "New name", true)), CancellationToken.None), Is.Null);
        Assert.That(await fixture.Find("deleteNameRule").PrepareAsync(Request(target), CancellationToken.None), Is.Null);
    }

    private static ZInTransaction Record(string provider, int id, string account, decimal? credit, decimal? debit) =>
        new(provider, id, account, Day, "Transfer", "Transfer", null, "Transfers", "Transfers", null, credit, debit, null, null, null, null);

    private static AIFunctionArguments Request<T>(T value) =>
        new() { ["request"] = JsonSerializer.SerializeToElement(value, JsonSerializerOptions.Web) };

    private sealed class Contexts : IDisposable
    {
        private readonly CapitecBankDbContext _capitec;
        private readonly DiscoveryBankDbContext _discovery;
        private readonly TransfersDbContext _transfers;
        private readonly TransactionRulesToolProvider _provider;

        public Contexts(IFinancialDataService service)
        {
            var encryptor = new PlaintextTestDataEncryptor();
            _capitec = new(new DbContextOptionsBuilder<CapitecBankDbContext>().Options, encryptor);
            _discovery = new(new DbContextOptionsBuilder<DiscoveryBankDbContext>().Options, encryptor);
            _transfers = new(new DbContextOptionsBuilder<TransfersDbContext>().Options, encryptor);
            _provider = new(service, _capitec, _discovery, _transfers);
        }

        public AgentWriteContract Find(string key) => _provider.GetTools().Single(tool => tool.OperationKey == key).WriteContract!;

        public void Dispose()
        {
            _capitec.Dispose();
            _discovery.Dispose();
            _transfers.Dispose();
        }
    }
}
