using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Financial;
using Microsoft.Extensions.AI;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class AccountWriteToolTests
{
    [Test]
    public async Task Rename_UsesOwnedExactAccountAndDoesNotRevealFullNumber()
    {
        var test = new Fixture();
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
        var test = new Fixture();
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
        var test = new Fixture();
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

    [Test]
    public async Task Rename_AppliesThroughTheServiceAndRejectsAStalePreview()
    {
        var test = new Fixture();
        var original = Account("123456789", ZInAccountKind.Transactional);
        var saved = original with { Name = "Household" };
        test.Service.GetAccountsAsync("capitec", Arg.Any<CancellationToken>()).Returns(new[] { original });
        test.Service.UpdateAccountAsync("Capitec", original.AccountNumber,
            new UpdateZInAccountRequest("Household"), Arg.Any<CancellationToken>()).Returns(saved);

        var contract = test.Find(AccountsCapability.Operations.RenameAccount);
        var request = Args(new ChatRenameAccountRequest(new("Capitec", "6789"), "Household"));
        var preview = await contract.PrepareAsync(request, CancellationToken.None);
        test.Service.GetAccountsAsync("capitec", Arg.Any<CancellationToken>())
            .Returns(new[] { original with { Name = "Changed in the UI" } });

        Assert.That(await contract.CommitAsync(request, preview!.StateToken, CancellationToken.None), Is.False);
        await test.Service.DidNotReceive().UpdateAccountAsync(Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<UpdateZInAccountRequest>(), Arg.Any<CancellationToken>());

        var fresh = await contract.PrepareAsync(request, CancellationToken.None);
        Assert.That(await contract.CommitAsync(request, fresh!.StateToken, CancellationToken.None), Is.True);
        await test.Service.Received(1).UpdateAccountAsync("Capitec", original.AccountNumber,
            new UpdateZInAccountRequest("Household"), Arg.Any<CancellationToken>());
        await test.Service.Received(2).InBankWriteTransactionAsync("capitec",
            Arg.Any<Func<CancellationToken, Task<bool>>>(), Arg.Any<Func<bool, bool>>(), Arg.Any<CancellationToken>());
    }

    private static ZInAccount Account(string number, ZInAccountKind kind) =>
        new("Capitec", number, kind.ToString(), kind, "Account " + number, null, null, null, null, null,
            null, null, null, null, null, null, [], []);

    private static AIFunctionArguments Args(object request) => new() { ["request"] = request };

    private sealed class Fixture
    {

        public IFinancialDataService Service { get; } = Substitute.For<IFinancialDataService>();

        public Fixture()
        {
            Service.InBankWriteTransactionAsync(Arg.Any<string>(), Arg.Any<Func<CancellationToken, Task<bool>>>(),
                    Arg.Any<Func<bool, bool>>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<Func<CancellationToken, Task<bool>>>()(call.Arg<CancellationToken>()));
        }

        public AgentWriteContract Find(string operation) => new AccountsToolProvider(Service).GetTools()
            .Single(tool => tool.Kind == AgentPermissionKind.Write && tool.OperationKey == operation).WriteContract!;

    }
}
