using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
using KMLabs.ZakaInsights.DTOs.Categorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class CustomCategoryWriteTests
{
    [Test]
    public void Writes_UseTheSameProviderAndHaveExactManualPermissionDescriptors()
    {
        using var fixture = new Fixture();
        var keys = new[]
        {
            TransactionsCapability.Operations.CreateCustomCategory,
            TransactionsCapability.Operations.UpdateCustomCategory,
            TransactionsCapability.Operations.DeleteCustomCategory
        };
        var registered = fixture.Provider.GetTools().Where(tool => tool.Kind == AgentPermissionKind.Write).ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(registered.Select(tool => tool.OperationKey), Is.EquivalentTo(keys));
            Assert.That(registered.All(tool => tool.WriteContract is { AllowsAutoApproval: false }), Is.True);
            Assert.That(registered.All(tool => tool.SubAreaKey == TransactionsCapability.Categories), Is.True);
        });
    }

    [Test]
    public async Task Create_PreparesWithoutMutationAndCommitsThroughTheExistingService()
    {
        using var fixture = new Fixture();
        var created = new CustomTransactionCategory(17, "Travel", DateTime.UtcNow, DateTime.UtcNow);
        fixture.Service.CreateCustomTransactionCategoryAsync(new("Travel"), Arg.Any<CancellationToken>()).Returns(created);
        var tool = fixture.Find(TransactionsCapability.Operations.CreateCustomCategory);
        var request = Request(new SaveCustomTransactionCategoryRequest("  Travel  "));

        var preview = await tool.PrepareAsync(request, CancellationToken.None);
        Assert.That(preview?.Target, Is.EqualTo("Travel"));
        await fixture.Service.DidNotReceive().CreateCustomTransactionCategoryAsync(
            Arg.Any<SaveCustomTransactionCategoryRequest>(), Arg.Any<CancellationToken>());

        Assert.That(await tool.CommitAsync(request, preview!.StateToken, CancellationToken.None), Is.True);
        await fixture.Service.Received(1).CreateCustomTransactionCategoryAsync(new("Travel"), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Create_RejectsInvalidDuplicateOrChangedStateWithoutMutation()
    {
        using var fixture = new Fixture();
        var tool = fixture.Find(TransactionsCapability.Operations.CreateCustomCategory);
        var request = Request(new SaveCustomTransactionCategoryRequest("Travel"));
        var preview = await tool.PrepareAsync(request, CancellationToken.None);
        fixture.Categories.FindCategoryAsync("Travel", Arg.Any<CancellationToken>())
            .Returns(new CustomTransactionCategory(17, "Travel", DateTime.UtcNow, DateTime.UtcNow));

        Assert.That(await tool.PrepareAsync(Request(new SaveCustomTransactionCategoryRequest(new string('a', 151))), CancellationToken.None), Is.Null);
        Assert.That(await tool.PrepareAsync(request, CancellationToken.None), Is.Null);
        Assert.That(await tool.CommitAsync(request, preview!.StateToken, CancellationToken.None), Is.False);
        await fixture.Service.DidNotReceive().CreateCustomTransactionCategoryAsync(
            Arg.Any<SaveCustomTransactionCategoryRequest>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task UpdateAndDelete_RejectNonOwnedOrProtectedCategoryIdentifiers()
    {
        using var fixture = new Fixture();
        fixture.Categories.GetCategoriesAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<CustomTransactionCategory>());
        var rename = new ChatCustomCategoryEditRequest(99, "New name");
        var delete = new AIFunctionArguments { ["categoryId"] = 99 };

        Assert.That(await fixture.Find(TransactionsCapability.Operations.UpdateCustomCategory)
            .PrepareAsync(Request(rename), CancellationToken.None), Is.Null);
        Assert.That(await fixture.Find(TransactionsCapability.Operations.DeleteCustomCategory)
            .PrepareAsync(delete, CancellationToken.None), Is.Null);
        await fixture.Service.DidNotReceive().UpdateCustomTransactionCategoryAsync(99,
            Arg.Any<SaveCustomTransactionCategoryRequest>(), Arg.Any<CancellationToken>());
        await fixture.Service.DidNotReceive().DeleteCustomTransactionCategoryAsync(99, Arg.Any<CancellationToken>());
    }

    private static AIFunctionArguments Request(object value) => new() { ["request"] = value };

    private sealed class Fixture : IDisposable
    {
        private readonly CategorizationDbContext _database =
            new(new DbContextOptionsBuilder<CategorizationDbContext>().Options);

        public Fixture()
        {
            var user = Substitute.For<ICurrentUserContext>();
            user.UserId.Returns("test-owner");
            Provider = new CategorizationToolProvider(Substitute.For<ITransactionCategorizationService>(),
                Categories, Service, user, _database);
        }

        public ICustomTransactionCategoryService Categories { get; } = Substitute.For<ICustomTransactionCategoryService>();
        public IFinancialDataService Service { get; } = Substitute.For<IFinancialDataService>();
        public CategorizationToolProvider Provider { get; }

        public AgentWriteContract Find(string key) => Provider.GetTools().Single(tool => tool.OperationKey == key).WriteContract!;

        public void Dispose() => _database.Dispose();
    }
}
