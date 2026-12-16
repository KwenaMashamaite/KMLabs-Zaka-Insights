using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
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
public sealed class AccountWriteToolTests
{
    [Test]
    public async Task Rename_UsesOwnedExactAccountAndDoesNotRevealFullNumber()
    {
        using var test = new Fixture();
        test.Service.GetAccountsAsync("capitec", Arg.Any<CancellationToken>())
            .Returns(new[] { Account("123456789", ZInAccountKind.Transactional) });
        var tool = test.Find(AccountsCapability.Operations.RenameAccount);
        var plan = await tool.PrepareAsync(Args(new ChatRenameAccountRequest(new("Capitec", "6789"), "Household")), CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(plan?.Target, Is.EqualTo("Capitec account ending 6789"));
            Assert.That(string.Join(" ", plan?.Changes ?? []), Does.Contain("Household").And.Not.Contain("123456789"));
            Assert.That(tool.AllowsAutoApproval, Is.False);
        });
        await test.Service.DidNotReceive().UpdateAccountAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<UpdateZInAccountRequest>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Rename_RejectsAmbiguousSuffixAndWrongProvider()
    {
        using var test = new Fixture();
        test.Service.GetAccountsAsync("capitec", Arg.Any<CancellationToken>()).Returns(new[]
        {
            Account("123456789", ZInAccountKind.Transactional), Account("111116789", ZInAccountKind.Transactional)
        });
        var tool = test.Find(AccountsCapability.Operations.RenameAccount);
        Assert.That(await tool.PrepareAsync(Args(new ChatRenameAccountRequest(new("capitec", "6789"), "Household")), CancellationToken.None), Is.Null);
        Assert.That(await tool.PrepareAsync(Args(new ChatRenameAccountRequest(new("unsupported", "6789"), "Household")), CancellationToken.None), Is.Null);
    }

    [Test]
    public async Task CreditTarget_RejectsZeroOverMaximumAndNonCredit_AndAcceptsOneHundred()
    {
        using var test = new Fixture();
        test.Service.GetAccountsAsync("capitec", Arg.Any<CancellationToken>())
            .Returns(new[] { Account("123456789", ZInAccountKind.Credit), Account("123450000", ZInAccountKind.Savings) });
        test.Service.GetCreditUtilizationAsync("Capitec", "123456789", Arg.Any<CancellationToken>())
            .Returns(new ZInCreditUtilization(1000m, 30m, []));
        var tool = test.Find(AccountsCapability.Operations.UpdateUtilizationTarget);
        Assert.That(await tool.PrepareAsync(Args(new ChatCreditTargetRequest(new("capitec", "6789"), 0m)), CancellationToken.None), Is.Null);
        Assert.That(await tool.PrepareAsync(Args(new ChatCreditTargetRequest(new("capitec", "6789"), 100.01m)), CancellationToken.None), Is.Null);
        Assert.That(await tool.PrepareAsync(Args(new ChatCreditTargetRequest(new("capitec", "0000"), 30m)), CancellationToken.None), Is.Null);
        var plan = await tool.PrepareAsync(Args(new ChatCreditTargetRequest(new("capitec", "6789"), 100m)), CancellationToken.None);
        Assert.That(plan?.Changes, Does.Contain("Credit utilization target: 30% → 100%."));
        await test.Service.DidNotReceive().SetCreditUtilizationTargetAsync(Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<UpdateZInUtilizationTargetRequest>(), Arg.Any<CancellationToken>());
    }

    private static ZInAccount Account(string number, ZInAccountKind kind) =>
        new("Capitec", number, kind.ToString(), kind, "Account " + number, null, null, null, null, null,
            null, null, null, null, null, null, [], []);

    private static AIFunctionArguments Args(object request) => new() { ["request"] = request };

    private sealed class Fixture : IDisposable
    {
        private readonly CapitecBankDbContext _capitec =
            new(new DbContextOptionsBuilder<CapitecBankDbContext>().Options, new PlaintextTestDataEncryptor());
        private readonly DiscoveryBankDbContext _discovery =
            new(new DbContextOptionsBuilder<DiscoveryBankDbContext>().Options, new PlaintextTestDataEncryptor());
        private readonly TransfersDbContext _transfers =
            new(new DbContextOptionsBuilder<TransfersDbContext>().Options, new PlaintextTestDataEncryptor());

        public IFinancialDataService Service { get; } = Substitute.For<IFinancialDataService>();

        public AgentWriteContract Find(string operation) => new FinancialDataAccountsToolProvider(
            new FinancialDataToolProvider(Service, _capitec, _discovery, _transfers)).GetTools()
            .Single(tool => tool.Kind == AgentPermissionKind.Write && tool.OperationKey == operation).WriteContract!;

        public void Dispose()
        {
            _transfers.Dispose();
            _discovery.Dispose();
            _capitec.Dispose();
        }
    }
}
