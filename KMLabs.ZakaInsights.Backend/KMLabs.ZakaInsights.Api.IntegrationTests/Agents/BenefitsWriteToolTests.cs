using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Context;
using KMLabs.ZakaInsights.DTOs.Benefits;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class BenefitsWriteToolTests
{
    [Test]
    public async Task Limit_UsesExactOwnedCardAndAllowsZeroWithoutMutatingDuringPreview()
    {
        using var test = new Fixture();
        var contract = test.Find();
        var preview = await contract.PrepareAsync(Args("StandardBank", 7, 0m), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(preview?.Target, Is.EqualTo("Standard Bank petrol card (#7)"));
            Assert.That(preview?.Changes, Does.Contain("This changes tracking in ZakaInsights only, not the actual bank card limit."));
            Assert.That(preview?.ManualOnly, Is.True);
            Assert.That(contract.AllowsAutoApproval, Is.False);
        });
        await test.Service.DidNotReceive().UpdatePetrolCardLimitAsync(Arg.Any<string>(), Arg.Any<int>(),
            Arg.Any<decimal>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Limit_RejectsNegativeUnknownUnsupportedOrUnchangedTargets()
    {
        using var test = new Fixture();
        var contract = test.Find();
        foreach (var arguments in new[] { Args("StandardBank", 7, -0.01m), Args("StandardBank", 17, 100m),
                     Args("Capitec", 7, 100m), Args("StandardBank", 7, 900m) })
        {
            Assert.That(await contract.PrepareAsync(arguments, CancellationToken.None), Is.Null);
        }

        await test.Service.DidNotReceive().UpdatePetrolCardLimitAsync(Arg.Any<string>(), Arg.Any<int>(),
            Arg.Any<decimal>(), Arg.Any<CancellationToken>());
    }

    private static AIFunctionArguments Args(string provider, int id, decimal limit) =>
        new() { ["request"] = new ChatTrackedPetrolCardLimitRequest(provider, id, limit) };

    private sealed class Fixture : IDisposable
    {
        private readonly StandardBankPetrolCardDbContext _database =
            new(new DbContextOptionsBuilder<StandardBankPetrolCardDbContext>().Options, new PlaintextTestDataEncryptor());

        public Fixture()
        {
            Service.GetPetrolCardsAsync(Arg.Any<CancellationToken>()).Returns(new[] { new PetrolCardBenefit(7, "Standard Bank", 900m, []) });
        }

        public IBenefitsService Service { get; } = Substitute.For<IBenefitsService>();

        public AgentWriteContract Find() => new BenefitsToolProvider(Service, _database).GetTools().Single(tool =>
            tool.Kind == AgentPermissionKind.Write && tool.OperationKey == BenefitsCapability.Operations.UpdateTrackedPetrolCardLimit).WriteContract!;

        public void Dispose() => _database.Dispose();
    }
}
