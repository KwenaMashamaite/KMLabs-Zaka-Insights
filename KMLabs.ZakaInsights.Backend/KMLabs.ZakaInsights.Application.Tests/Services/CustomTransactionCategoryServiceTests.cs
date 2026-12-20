using AutoMapper;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
using KMLabs.ZakaInsights.DataAccess.Categorization.Entities;
using KMLabs.ZakaInsights.DTOs.Categorization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using CustomCategoryEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.CustomTransactionCategory;
using TransactionCategoryEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.TransactionCategory;
using TransactionCategoryRuleEntity = KMLabs.ZakaInsights.DataAccess.Categorization.Entities.TransactionCategoryRule;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class CustomTransactionCategoryServiceTests
{
    private const string CurrentUserId = "current-user";
    private const string OtherUserId = "another-user";

    private SqliteConnection _connection = null!;
    private CategorizationDbContext _db = null!;
    private CustomTransactionCategoryService _service = null!;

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
        var mapperConfiguration = new MapperConfiguration(
            configuration => configuration.AddProfile<CategorizationMappingProfile>(),
            NullLoggerFactory.Instance);
        _service = new CustomTransactionCategoryService(
            _db,
            currentUser,
            mapperConfiguration.CreateMapper());
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task GetCategoriesAsync_ReturnsCurrentUsersCategoriesOrderedByName()
    {
        _db.CustomTransactionCategories.AddRange(
            CreateCategory(1, CurrentUserId, "Utilities"),
            CreateCategory(2, CurrentUserId, "Food"),
            CreateCategory(3, OtherUserId, "Private"));
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var result = await _service.GetCategoriesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.Select(category => category.Name), Is.EqualTo(new[] { "Food", "Utilities" }));
            Assert.That(
                _db.ChangeTracker.Entries<CustomCategoryEntity>(),
                Is.Empty,
                "Read-only category queries must remain untracked.");
        });
    }

    [Test]
    public async Task GetCategoriesAsync_WhenCurrentUserHasNoCategories_ReturnsEmpty()
    {
        _db.CustomTransactionCategories.Add(CreateCategory(1, OtherUserId, "Private"));
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var result = await _service.GetCategoriesAsync();

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetCategoryAsync_ReturnsOwnedCategoryWithoutTracking()
    {
        _db.CustomTransactionCategories.Add(CreateCategory(1, CurrentUserId, "Food"));
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var result = await _service.GetCategoryAsync(1);

        Assert.Multiple(() =>
        {
            Assert.That(result.Id, Is.EqualTo(1));
            Assert.That(result.Name, Is.EqualTo("Food"));
            Assert.That(_db.ChangeTracker.Entries<CustomCategoryEntity>(), Is.Empty);
        });
    }

    [Test]
    public void GetCategoryAsync_WhenCategoryDoesNotExist_Throws()
    {
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.GetCategoryAsync(999));

        Assert.That(exception!.Message, Is.EqualTo("Transaction category not found."));
    }

    [Test]
    public async Task GetCategoryAsync_WhenOwnedByAnotherUser_Throws()
    {
        _db.CustomTransactionCategories.Add(CreateCategory(1, OtherUserId, "Private"));
        await _db.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.GetCategoryAsync(1));

        Assert.That(exception!.Message, Is.EqualTo("Transaction category not found."));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public async Task FindCategoryAsync_WithBlankName_ReturnsNullWithoutQueryResult(string name)
    {
        _db.CustomTransactionCategories.Add(CreateCategory(1, CurrentUserId, "Food"));
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var result = await _service.FindCategoryAsync(name);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.Null);
            Assert.That(_db.ChangeTracker.Entries<CustomCategoryEntity>(), Is.Empty);
        });
    }

    [Test]
    public async Task FindCategoryAsync_TrimsAndMatchesNameCaseInsensitively()
    {
        _db.CustomTransactionCategories.Add(CreateCategory(1, CurrentUserId, "Groceries"));
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var result = await _service.FindCategoryAsync("  gRoCeRiEs  ");

        Assert.Multiple(() =>
        {
            Assert.That(result?.Id, Is.EqualTo(1));
            Assert.That(result?.Name, Is.EqualTo("Groceries"));
            Assert.That(_db.ChangeTracker.Entries<CustomCategoryEntity>(), Is.Empty);
        });
    }

    [Test]
    public async Task FindCategoryAsync_DoesNotReturnAnotherUsersCategory()
    {
        _db.CustomTransactionCategories.Add(CreateCategory(1, OtherUserId, "Groceries"));
        await _db.SaveChangesAsync();

        var result = await _service.FindCategoryAsync("Groceries");

        Assert.That(result, Is.Null);
    }

    [Test]
    public void CreateCategoryAsync_WithNullRequest_Throws()
    {
        Assert.ThrowsAsync<ArgumentNullException>(
            () => _service.CreateCategoryAsync(null!));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\r\n")]
    public void CreateCategoryAsync_WithBlankName_Throws(string name)
    {
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateCategoryAsync(
                new SaveCustomTransactionCategoryRequest(name)));

        Assert.That(exception!.Message, Is.EqualTo("Category name is required."));
    }

    [Test]
    public async Task CreateCategoryAsync_WithDuplicateNameIgnoringCaseAndWhitespace_Throws()
    {
        _db.CustomTransactionCategories.Add(CreateCategory(1, CurrentUserId, "Groceries"));
        await _db.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateCategoryAsync(
                new SaveCustomTransactionCategoryRequest("  groceries  ")));

        Assert.Multiple(() =>
        {
            Assert.That(
                exception!.Message,
                Is.EqualTo("A transaction category with this name already exists."));
            Assert.That(_db.CustomTransactionCategories.Count(), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task CreateCategoryAsync_AllowsSameNameForDifferentUsers()
    {
        _db.CustomTransactionCategories.Add(CreateCategory(1, OtherUserId, "Groceries"));
        await _db.SaveChangesAsync();

        var result = await _service.CreateCategoryAsync(
            new SaveCustomTransactionCategoryRequest("Groceries"));

        Assert.Multiple(() =>
        {
            Assert.That(result.Name, Is.EqualTo("Groceries"));
            Assert.That(
                _db.CustomTransactionCategories.Count(category => category.Name == "Groceries"),
                Is.EqualTo(2));
        });
    }

    [Test]
    public async Task CreateCategoryAsync_TrimsNameSetsOwnershipAndTimestamps()
    {
        var before = DateTime.UtcNow;

        var result = await _service.CreateCategoryAsync(
            new SaveCustomTransactionCategoryRequest("  Household  "));

        var entity = await _db.CustomTransactionCategories.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(entity.UserId, Is.EqualTo(CurrentUserId));
            Assert.That(entity.Name, Is.EqualTo("Household"));
            Assert.That(entity.CreatedAtUtc, Is.GreaterThanOrEqualTo(before));
            Assert.That(entity.UpdatedAtUtc, Is.EqualTo(entity.CreatedAtUtc));
            Assert.That(result.Id, Is.EqualTo(entity.Id));
            Assert.That(result.Name, Is.EqualTo("Household"));
        });
    }

    [Test]
    public void UpdateCategoryAsync_WithNullRequest_Throws()
    {
        Assert.ThrowsAsync<ArgumentNullException>(
            () => _service.UpdateCategoryAsync(1, null!));
    }

    [Test]
    public void UpdateCategoryAsync_WithBlankName_ThrowsBeforeCategoryLookup()
    {
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateCategoryAsync(
                999,
                new SaveCustomTransactionCategoryRequest(" ")));

        Assert.That(exception!.Message, Is.EqualTo("Category name is required."));
    }

    [Test]
    public void UpdateCategoryAsync_WhenCategoryDoesNotExist_Throws()
    {
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateCategoryAsync(
                999,
                new SaveCustomTransactionCategoryRequest("Food")));

        Assert.That(exception!.Message, Is.EqualTo("Transaction category not found."));
    }

    [Test]
    public async Task UpdateCategoryAsync_WhenOwnedByAnotherUser_ThrowsWithoutMutation()
    {
        var category = CreateCategory(1, OtherUserId, "Private");
        _db.CustomTransactionCategories.Add(category);
        await _db.SaveChangesAsync();

        Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateCategoryAsync(
                category.Id,
                new SaveCustomTransactionCategoryRequest("Exposed")));
        await _db.Entry(category).ReloadAsync();

        Assert.That(category.Name, Is.EqualTo("Private"));
    }

    [Test]
    public async Task UpdateCategoryAsync_WithAnotherOwnedCategoryName_ThrowsCaseInsensitively()
    {
        _db.CustomTransactionCategories.AddRange(
            CreateCategory(1, CurrentUserId, "Food"),
            CreateCategory(2, CurrentUserId, "Utilities"));
        await _db.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateCategoryAsync(
                1,
                new SaveCustomTransactionCategoryRequest(" utilities ")));

        Assert.That(
            exception!.Message,
            Is.EqualTo("A transaction category with this name already exists."));
    }

    [Test]
    public async Task UpdateCategoryAsync_WithUnchangedName_DoesNotChangeTimestamp()
    {
        var originalUpdatedAt = new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
        var category = CreateCategory(1, CurrentUserId, "Food");
        category.UpdatedAtUtc = originalUpdatedAt;
        _db.CustomTransactionCategories.Add(category);
        await _db.SaveChangesAsync();

        var result = await _service.UpdateCategoryAsync(
            category.Id,
            new SaveCustomTransactionCategoryRequest("Food"));

        Assert.Multiple(() =>
        {
            Assert.That(result.Name, Is.EqualTo("Food"));
            Assert.That(result.UpdatedAtUtc, Is.EqualTo(originalUpdatedAt));
            Assert.That(_db.Entry(category).State, Is.EqualTo(EntityState.Unchanged));
        });
    }

    [Test]
    public async Task UpdateCategoryAsync_CaseOnlyRenameIsPersisted()
    {
        var category = CreateCategory(1, CurrentUserId, "food");
        _db.CustomTransactionCategories.Add(category);
        await _db.SaveChangesAsync();
        var previousUpdatedAt = category.UpdatedAtUtc;

        var result = await _service.UpdateCategoryAsync(
            category.Id,
            new SaveCustomTransactionCategoryRequest("Food"));

        Assert.Multiple(() =>
        {
            Assert.That(result.Name, Is.EqualTo("Food"));
            Assert.That(result.UpdatedAtUtc, Is.GreaterThan(previousUpdatedAt));
        });
    }

    [Test]
    public async Task UpdateCategoryAsync_RenamesOnlyCurrentUsersMatchingRules()
    {
        var category = CreateCategory(1, CurrentUserId, "Household");
        var ruleOwner = CreateRuleOwner(10, CurrentUserId);
        var otherRuleOwner = CreateRuleOwner(11, OtherUserId);
        ruleOwner.Rules.Add(CreateRule(20, CurrentUserId, "Household"));
        ruleOwner.Rules.Add(CreateRule(21, CurrentUserId, "Other"));
        otherRuleOwner.Rules.Add(CreateRule(22, OtherUserId, "Household"));
        _db.CustomTransactionCategories.Add(category);
        _db.TransactionCategories.AddRange(ruleOwner, otherRuleOwner);
        await _db.SaveChangesAsync();

        var result = await _service.UpdateCategoryAsync(
            category.Id,
            new SaveCustomTransactionCategoryRequest("  Home  "));

        var rules = await _db.TransactionCategoryRules
            .OrderBy(rule => rule.Id)
            .ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(result.Name, Is.EqualTo("Home"));
            Assert.That(rules.Single(rule => rule.Id == 20).Category, Is.EqualTo("Home"));
            Assert.That(rules.Single(rule => rule.Id == 21).Category, Is.EqualTo("Other"));
            Assert.That(rules.Single(rule => rule.Id == 22).Category, Is.EqualTo("Household"));
        });
    }

    [Test]
    public void DeleteCategoryAsync_WhenCategoryDoesNotExist_Throws()
    {
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.DeleteCategoryAsync(999));

        Assert.That(exception!.Message, Is.EqualTo("Transaction category not found."));
    }

    [Test]
    public async Task DeleteCategoryAsync_WhenOwnedByAnotherUser_ThrowsWithoutDeletion()
    {
        _db.CustomTransactionCategories.Add(CreateCategory(1, OtherUserId, "Private"));
        await _db.SaveChangesAsync();

        Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.DeleteCategoryAsync(1));

        Assert.That(_db.CustomTransactionCategories.Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task DeleteCategoryAsync_RemovesCategoryAndOnlyCurrentUsersMatchingRules()
    {
        var category = CreateCategory(1, CurrentUserId, "Household");
        var ruleOwner = CreateRuleOwner(10, CurrentUserId);
        var otherRuleOwner = CreateRuleOwner(11, OtherUserId);
        ruleOwner.Rules.Add(CreateRule(20, CurrentUserId, "Household"));
        ruleOwner.Rules.Add(CreateRule(21, CurrentUserId, "Other"));
        otherRuleOwner.Rules.Add(CreateRule(22, OtherUserId, "Household"));
        _db.CustomTransactionCategories.Add(category);
        _db.TransactionCategories.AddRange(ruleOwner, otherRuleOwner);
        await _db.SaveChangesAsync();

        await _service.DeleteCategoryAsync(category.Id);

        var remainingRuleIds = await _db.TransactionCategoryRules
            .OrderBy(rule => rule.Id)
            .Select(rule => rule.Id)
            .ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(_db.CustomTransactionCategories.Count(), Is.Zero);
            Assert.That(remainingRuleIds, Is.EqualTo(new[] { 21, 22 }));
        });
    }

    [Test]
    public void GetCategoriesAsync_WithCancelledToken_PropagatesCancellation()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        Assert.ThrowsAsync<OperationCanceledException>(
            () => _service.GetCategoriesAsync(cancellationSource.Token));
    }

    [Test]
    public void CreateCategoryAsync_WithCancelledToken_DoesNotPersistCategory()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        Assert.ThrowsAsync<OperationCanceledException>(
            () => _service.CreateCategoryAsync(
                new SaveCustomTransactionCategoryRequest("Food"),
                cancellationSource.Token));
        Assert.That(_db.CustomTransactionCategories.Count(), Is.Zero);
    }

    [Test]
    public async Task SaveCategoryAsync_RoundTripsIconAndPreservesItDuringNameOnlyChanges()
    {
        var created = await _service.CreateCategoryAsync(new("Car care", "custom-car-wash"));
        var updated = await _service.UpdateCategoryAsync(created.Id, new("Car care", "custom-car-insurance"));
        var renamed = await _service.UpdateCategoryAsync(created.Id, new("Car expenses"));
        _db.ChangeTracker.Clear();
        var stored = await _service.GetCategoryAsync(created.Id);

        Assert.Multiple(() =>
        {
            Assert.That(created.Icon, Is.EqualTo("custom-car-wash"));
            Assert.That(updated.Name, Is.EqualTo("Car care"));
            Assert.That(updated.Icon, Is.EqualTo("custom-car-insurance"));
            Assert.That(renamed.Icon, Is.EqualTo("custom-car-insurance"));
            Assert.That(stored.Name, Is.EqualTo("Car expenses"));
            Assert.That(stored.Icon, Is.EqualTo("custom-car-insurance"));
        });
    }

    [TestCase("")]
    [TestCase("Custom-Car")]
    [TestCase("../custom-car")]
    [TestCase("custom--car")]
    public void CreateCategoryAsync_RejectsInvalidIconWithoutPersisting(string icon)
    {
        var failure = Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.CreateCategoryAsync(new("Car care", icon)));

        Assert.That(failure!.Message, Is.EqualTo("The category icon is invalid."));
        Assert.That(_db.CustomTransactionCategories, Is.Empty);
    }

    private static CustomCategoryEntity CreateCategory(
        int id,
        string userId,
        string name)
    {
        var createdAt = new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
        return new CustomCategoryEntity
        {
            Id = id,
            UserId = userId,
            Name = name,
            CreatedAtUtc = createdAt,
            UpdatedAtUtc = createdAt
        };
    }

    private static TransactionCategoryEntity CreateRuleOwner(
        int id,
        string userId) =>
        new()
        {
            Id = id,
            UserId = userId,
            Name = $"Rule owner {id}",
            Icon = "category",
            CreatedAtUtc = DateTime.UtcNow
        };

    private static TransactionCategoryRuleEntity CreateRule(
        int id,
        string userId,
        string category) =>
        new()
        {
            Id = id,
            UserId = userId,
            Provider = "Capitec",
            Category = category
        };
}
