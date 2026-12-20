using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
using KMLabs.ZakaInsights.DTOs.Categorization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using BankCategoryIconEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.BankTransactionCategoryIcon;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class BankTransactionCategoryIconTests
{
    private const string CurrentUserId = "current-user";
    private const string OtherUserId = "another-user";

    private SqliteConnection _connection = null!;
    private CategorizationDbContext _db = null!;
    private TransactionCategorizationService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _db = new CategorizationDbContext(
            new DbContextOptionsBuilder<CategorizationDbContext>()
                .UseSqlite(_connection)
                .Options);
        await _db.Database.EnsureCreatedAsync();

        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(CurrentUserId);

        var capitec = Substitute.For<ICapitecBankService>();
        capitec.GetTransactionCategoriesAsync(Arg.Any<CancellationToken>(), false)
            .Returns(new[] { "Groceries", "Fees" });

        var discovery = Substitute.For<IDiscoveryBankService>();
        discovery.GetTransactionCategoriesAsync(Arg.Any<CancellationToken>(), false)
            .Returns(new[] { "groceries", "Fuel" });

        var mapping = new MapperConfiguration(
            configuration => configuration.AddProfile<CategorizationMappingProfile>(),
            NullLoggerFactory.Instance);

        _service = new TransactionCategorizationService(
            _db,
            capitec,
            discovery,
            Substitute.For<IFinancialDataService>(),
            Substitute.For<ICustomTransactionCategoryService>(),
            currentUser,
            Substitute.For<IServiceProvider>(),
            NullLogger<TransactionCategorizationService>.Instance,
            mapping.CreateMapper());
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task GetBankCategoryIconsAsync_WithoutAnAssignment_DoesNotInventIcons()
    {
        await SeedOtherUserIconAsync();

        Assert.That(await _service.GetBankCategoryIconsAsync(), Is.Empty);
        Assert.That(await _db.BankTransactionCategoryIcons.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task SaveBankCategoryIconAsync_SameNameAcrossProviders_UpdatesOnlyOwnersAssignment()
    {
        await SeedOtherUserIconAsync();

        var created = await _service.SaveBankCategoryIconAsync(new(" Groceries ", "fruit"));
        _db.ChangeTracker.Clear();
        var updated = await _service.SaveBankCategoryIconAsync(new("groceries", "groceries"));
        _db.ChangeTracker.Clear();
        var icons = await _service.GetBankCategoryIconsAsync();

        Assert.That(created, Is.EqualTo(new BankTransactionCategoryIcon("Groceries", "fruit")));
        Assert.That(updated, Is.EqualTo(new BankTransactionCategoryIcon("Groceries", "groceries")));
        Assert.That(icons, Is.EqualTo(new[] { updated }));
        Assert.That(await _db.BankTransactionCategoryIcons.CountAsync(), Is.EqualTo(2));
        Assert.That(
            (await _db.BankTransactionCategoryIcons.SingleAsync(icon => icon.UserId == OtherUserId)).Icon,
            Is.EqualTo("shopping-bag"));
        Assert.That(await _db.CustomTransactionCategories.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task SaveBankCategoryIconAsync_NullIconOnDiscoveryCategory_ClearsPreference()
    {
        var set = await _service.SaveBankCategoryIconAsync(new("Fuel", "fuel"));
        var cleared = await _service.SaveBankCategoryIconAsync(new("fuel", null));
        var alreadyClear = await _service.SaveBankCategoryIconAsync(new("Fuel", null));

        Assert.That(set.Icon, Is.EqualTo("fuel"));
        Assert.That(cleared, Is.EqualTo(new BankTransactionCategoryIcon("Fuel", null)));
        Assert.That(alreadyClear, Is.EqualTo(cleared));
        Assert.That(await _db.BankTransactionCategoryIcons.CountAsync(), Is.Zero);
    }

    [TestCase("Other user's category", "groceries", "Bank category not found.")]
    [TestCase(" ", "groceries", "Bank category is required.")]
    [TestCase("Groceries", "Groceries", "The category icon is invalid.")]
    [TestCase("Groceries", "two--words", "The category icon is invalid.")]
    public async Task SaveBankCategoryIconAsync_InvalidSelection_DoesNotWrite(string category, string icon, string expected)
    {
        var error = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.SaveBankCategoryIconAsync(new(category, icon)));

        Assert.That(error!.Message, Is.EqualTo(expected));
        Assert.That(await _db.BankTransactionCategoryIcons.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task SaveBankCategoryIconAsync_Cancelled_DoesNotWrite()
    {
        Assert.ThrowsAsync<OperationCanceledException>(
            () => _service.SaveBankCategoryIconAsync(new("Groceries", "fruit"), new CancellationToken(true)));
        Assert.That(await _db.BankTransactionCategoryIcons.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task DeleteUserDataAsync_OwnerDeleted_RemovesOnlyTheirIcons()
    {
        await SeedOtherUserIconAsync();
        await _service.SaveBankCategoryIconAsync(new("Groceries", "fruit"));

        await _service.DeleteUserDataAsync(CurrentUserId);
        _db.ChangeTracker.Clear();
        var selection = await _db.BankTransactionCategoryIcons.SingleAsync();

        Assert.That(selection.UserId, Is.EqualTo(OtherUserId));
        Assert.That(selection.Icon, Is.EqualTo("shopping-bag"));
    }

    private async Task SeedOtherUserIconAsync()
    {
        _db.BankTransactionCategoryIcons.Add(new BankCategoryIconEntity
        {
            UserId = OtherUserId,
            CategoryKey = "GROCERIES",
            Category = "Groceries",
            Icon = "shopping-bag"
        });
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
    }
}
