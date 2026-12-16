using System.Transactions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DataAccess.Chat.Context;
using KMLabs.ZakaInsights.DataAccess.Chat.Entities;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class DataDeletionServiceTests
{
    private const string UserId = "user-1";
    private SqliteConnection _connection = null!;
    private SqliteConnection _settingsConnection = null!;
    private SqliteConnection _chatConnection = null!;
    private AuthDbContext _db = null!;
    private SettingsDbContext _settingsDb = null!;
    private ChatDbContext _chatDb = null!;
    private ICapitecBankService _capitec = null!;
    private IDiscoveryBankService _discovery = null!;
    private ISavingsService _savings = null!;
    private ILoanService _loans = null!;
    private IBudgetService _budget = null!;
    private ITransactionCategorizationService _categorization = null!;
    private DataDeletionService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _settingsConnection = new SqliteConnection("Data Source=:memory:");
        _chatConnection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        await _settingsConnection.OpenAsync();
        await _chatConnection.OpenAsync();
        var options = new DbContextOptionsBuilder<AuthDbContext>()
            .UseSqlite(_connection)
            .ConfigureWarnings(warnings =>
                warnings.Ignore(RelationalEventId.AmbientTransactionWarning))
            .Options;
        _db = new AuthDbContext(options, new TestDataEncryptor());
        await _db.Database.EnsureCreatedAsync();
        var settingsOptions = new DbContextOptionsBuilder<SettingsDbContext>()
            .UseSqlite(_settingsConnection)
            .ConfigureWarnings(warnings =>
                warnings.Ignore(RelationalEventId.AmbientTransactionWarning))
            .Options;
        _settingsDb = new SettingsDbContext(settingsOptions, new TestDataEncryptor());
        await _settingsDb.Database.EnsureCreatedAsync();
        var chatOptions = new DbContextOptionsBuilder<ChatDbContext>()
            .UseSqlite(_chatConnection)
            .ConfigureWarnings(warnings =>
                warnings.Ignore(RelationalEventId.AmbientTransactionWarning))
            .Options;
        _chatDb = new ChatDbContext(chatOptions, new TestDataEncryptor());
        await _chatDb.Database.EnsureCreatedAsync();

        _capitec = Substitute.For<ICapitecBankService>();
        _discovery = Substitute.For<IDiscoveryBankService>();
        _savings = Substitute.For<ISavingsService>();
        _loans = Substitute.For<ILoanService>();
        _budget = Substitute.For<IBudgetService>();
        _categorization = Substitute.For<ITransactionCategorizationService>();
        _service = new DataDeletionService(
            _capitec,
            _discovery,
            _savings,
            _loans,
            _budget,
            _categorization,
            _db,
            _settingsDb,
            _chatDb,
            NullLogger<DataDeletionService>.Instance);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _settingsDb.DisposeAsync();
        await _chatDb.DisposeAsync();
        await _connection.DisposeAsync();
        await _settingsConnection.DisposeAsync();
        await _chatConnection.DisposeAsync();
    }

    [Test]
    public async Task DeleteUserDataAsync_DeletesEveryDomainInOrderWithinAmbientTransaction()
    {
        var calls = new List<string>();
        ConfigureSuccessfulDeletion(_capitec, "capitec", calls);
        ConfigureSuccessfulDeletion(_discovery, "discovery", calls);
        ConfigureSuccessfulDeletion(_savings, "savings", calls);
        ConfigureSuccessfulDeletion(_loans, "loans", calls);
        ConfigureSuccessfulDeletion(_budget, "budget", calls);
        ConfigureSuccessfulDeletion(_categorization, "categorization", calls);
        await SeedUserAsync(UserId, tokenCount: 2, includeSettings: true);
        await SeedUserAsync("other-user", tokenCount: 1, includeSettings: true);
        _db.ChangeTracker.Clear();
        using var cancellationSource = new CancellationTokenSource();

        await _service.DeleteUserDataAsync(UserId, cancellationSource.Token);

        _db.ChangeTracker.Clear();
        Assert.Multiple(() =>
        {
            Assert.That(
                calls,
                Is.EqualTo(new[] { "capitec", "discovery", "savings", "loans", "budget", "categorization" }));
            Assert.That(_db.Users.AsNoTracking().Select(user => user.Id), Is.EqualTo(new[] { "other-user" }));
            Assert.That(
                _db.AccessTokens.AsNoTracking().Select(token => token.UserId),
                Is.EqualTo(new[] { "other-user" }));
            Assert.That(
                _settingsDb.UserSettings.AsNoTracking().Select(settings => settings.UserId),
                Is.EqualTo(new[] { "other-user" }));
        });
        await AssertAllDependenciesReceivedExactlyOnce(UserId, cancellationSource.Token);
    }

    [Test]
    public async Task DeleteUserDataAsync_WithNoAuthenticationRecord_StillDeletesEveryDomain()
    {
        var calls = new List<string>();
        ConfigureSuccessfulDeletion(_capitec, "capitec", calls);
        ConfigureSuccessfulDeletion(_discovery, "discovery", calls);
        ConfigureSuccessfulDeletion(_savings, "savings", calls);
        ConfigureSuccessfulDeletion(_loans, "loans", calls);
        ConfigureSuccessfulDeletion(_budget, "budget", calls);
        ConfigureSuccessfulDeletion(_categorization, "categorization", calls);

        await _service.DeleteUserDataAsync("missing-user");

        Assert.That(
            calls,
            Is.EqualTo(new[] { "capitec", "discovery", "savings", "loans", "budget", "categorization" }));
    }

    [TestCase("capitec", 0)]
    [TestCase("discovery", 1)]
    [TestCase("savings", 2)]
    [TestCase("loans", 3)]
    [TestCase("budget", 4)]
    [TestCase("categorization", 5)]
    public async Task DeleteUserDataAsync_WhenDomainDeletionFails_StopsImmediatelyAndKeepsAuthenticationData(
        string failingDomain,
        int failingIndex)
    {
        var calls = new List<string>();
        var failure = new InvalidOperationException($"{failingDomain} deletion failed.");
        ConfigureDeletion(_capitec, "capitec", failingDomain, failure, calls);
        ConfigureDeletion(_discovery, "discovery", failingDomain, failure, calls);
        ConfigureDeletion(_savings, "savings", failingDomain, failure, calls);
        ConfigureDeletion(_loans, "loans", failingDomain, failure, calls);
        ConfigureDeletion(_budget, "budget", failingDomain, failure, calls);
        ConfigureDeletion(_categorization, "categorization", failingDomain, failure, calls);
        await SeedUserAsync(UserId, tokenCount: 1, includeSettings: true);
        _db.ChangeTracker.Clear();

        var actual = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.DeleteUserDataAsync(UserId));

        _db.ChangeTracker.Clear();
        var orderedDomains = new[] { "capitec", "discovery", "savings", "loans", "budget", "categorization" };
        Assert.Multiple(() =>
        {
            Assert.That(actual, Is.SameAs(failure));
            Assert.That(calls, Is.EqualTo(orderedDomains.Take(failingIndex + 1)));
            Assert.That(_db.Users.AsNoTracking().Any(user => user.Id == UserId), Is.True);
            Assert.That(_db.AccessTokens.AsNoTracking().Any(token => token.UserId == UserId), Is.True);
            Assert.That(_settingsDb.UserSettings.AsNoTracking().Any(settings => settings.UserId == UserId), Is.True);
        });
    }

    [Test]
    public async Task DeleteUserDataAsync_WhenCanceled_PropagatesExactTokenAndSkipsRemainingDomains()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();
        _capitec.DeleteUserDataAsync(UserId, cancellationSource.Token)
            .Returns(Task.FromCanceled(cancellationSource.Token));
        await SeedUserAsync(UserId, tokenCount: 1, includeSettings: true);
        _db.ChangeTracker.Clear();

        var exception = Assert.ThrowsAsync<TaskCanceledException>(
            () => _service.DeleteUserDataAsync(UserId, cancellationSource.Token));

        Assert.Multiple(() =>
        {
            Assert.That(exception!.CancellationToken, Is.EqualTo(cancellationSource.Token));
            Assert.That(_db.Users.AsNoTracking().Any(user => user.Id == UserId), Is.True);
        });
        await _discovery.DidNotReceive().DeleteUserDataAsync(
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
        await _savings.DidNotReceive().DeleteUserDataAsync(
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
        await _loans.DidNotReceive().DeleteUserDataAsync(
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
        await _budget.DidNotReceive().DeleteUserDataAsync(
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
        await _categorization.DidNotReceive().DeleteUserDataAsync(
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task DeleteUserDataAsync_DeletesAllOwnedAccessTokensBeforeUser()
    {
        ConfigureAllSuccessful();
        await SeedUserAsync(UserId, tokenCount: 3, includeSettings: false);
        _db.ChangeTracker.Clear();

        await _service.DeleteUserDataAsync(UserId);

        _db.ChangeTracker.Clear();
        Assert.Multiple(() =>
        {
            Assert.That(_db.AccessTokens.AsNoTracking(), Is.Empty);
            Assert.That(_db.Users.AsNoTracking(), Is.Empty);
        });
    }

    [Test]
    public async Task DeleteUserDataAsync_DeletesOnlyTheOwnersAssistantPermissions()
    {
        ConfigureAllSuccessful();
        var updatedAt = new DateTime(2026, 9, 1, 10, 0, 0, DateTimeKind.Utc);
        _chatDb.AgentToolPermissions.AddRange(
            new AgentToolPermission { OwnerUserId = UserId, CapabilityKey = "budgets", SubAreaKey = "details", UpdatedAt = updatedAt },
            new AgentToolPermission { OwnerUserId = "other-user", CapabilityKey = "budgets", SubAreaKey = "details", UpdatedAt = updatedAt });
        _chatDb.AgentToolOperationPermissions.AddRange(
            new AgentToolOperationPermission { OwnerUserId = UserId, CapabilityKey = "budgets", SubAreaKey = "details", OperationKey = "read", UpdatedAt = updatedAt },
            new AgentToolOperationPermission { OwnerUserId = "other-user", CapabilityKey = "budgets", SubAreaKey = "details", OperationKey = "read", UpdatedAt = updatedAt });
        await _chatDb.SaveChangesAsync();
        _chatDb.ChangeTracker.Clear();

        await _service.DeleteUserDataAsync(UserId);

        Assert.Multiple(() =>
        {
            Assert.That(_chatDb.AgentToolPermissions.AsNoTracking().Select(row => row.OwnerUserId), Is.EqualTo(new[] { "other-user" }));
            Assert.That(_chatDb.AgentToolOperationPermissions.AsNoTracking().Select(row => row.OwnerUserId), Is.EqualTo(new[] { "other-user" }));
        });
    }

    private async Task SeedUserAsync(
        string userId,
        int tokenCount,
        bool includeSettings)
    {
        var user = new AuthUser
        {
            Id = userId,
            Name = "Test",
            Surname = "User",
            Email = $"{userId}@example.com",
            NormalizedEmail = $"{userId}@example.com".ToUpperInvariant(),
            EmailVerified = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        if (includeSettings)
        {
            _settingsDb.UserSettings.Add(new UserSettings
            {
                UserId = userId,
                UpdatedAt = DateTime.UtcNow
            });
            await _settingsDb.SaveChangesAsync();
        }

        for (var index = 0; index < tokenCount; index++)
        {
            user.AccessTokens.Add(new AuthAccessToken
            {
                UserId = userId,
                TokenHash = $"{userId}-token-{index}",
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddHours(1)
            });
        }

        _db.Users.Add(user);
        await _db.SaveChangesAsync();
    }

    private void ConfigureAllSuccessful()
    {
        var calls = new List<string>();
        ConfigureSuccessfulDeletion(_capitec, "capitec", calls);
        ConfigureSuccessfulDeletion(_discovery, "discovery", calls);
        ConfigureSuccessfulDeletion(_savings, "savings", calls);
        ConfigureSuccessfulDeletion(_loans, "loans", calls);
        ConfigureSuccessfulDeletion(_budget, "budget", calls);
        ConfigureSuccessfulDeletion(_categorization, "categorization", calls);
    }

    private static void ConfigureSuccessfulDeletion<T>(
        T dependency,
        string name,
        ICollection<string> calls)
        where T : class
    {
        switch (dependency)
        {
            case ICapitecBankService capitec:
                capitec.DeleteUserDataAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
                    .Returns(call => Complete(call, name, calls));
                break;
            case IDiscoveryBankService discovery:
                discovery.DeleteUserDataAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
                    .Returns(call => Complete(call, name, calls));
                break;
            case ISavingsService savings:
                savings.DeleteUserDataAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
                    .Returns(call => Complete(call, name, calls));
                break;
            case ILoanService loans:
                loans.DeleteUserDataAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
                    .Returns(call => Complete(call, name, calls));
                break;
            case IBudgetService budget:
                budget.DeleteUserDataAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
                    .Returns(call => Complete(call, name, calls));
                break;
            case ITransactionCategorizationService categorization:
                categorization.DeleteUserDataAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
                    .Returns(call => Complete(call, name, calls));
                break;
        }
    }

    private static Task Complete(
        NSubstitute.Core.CallInfo call,
        string name,
        ICollection<string> calls)
    {
        Assert.Multiple(() =>
        {
            Assert.That(call.ArgAt<string>(0), Is.EqualTo(UserId).Or.EqualTo("missing-user"));
            Assert.That(Transaction.Current, Is.Not.Null);
        });
        calls.Add(name);
        return Task.CompletedTask;
    }

    private static void ConfigureDeletion<T>(
        T dependency,
        string name,
        string failingDomain,
        Exception failure,
        ICollection<string> calls)
        where T : class
    {
        Task Delete(NSubstitute.Core.CallInfo _)
        {
            calls.Add(name);
            Assert.That(Transaction.Current, Is.Not.Null);
            return name == failingDomain ? Task.FromException(failure) : Task.CompletedTask;
        }

        switch (dependency)
        {
            case ICapitecBankService capitec:
                capitec.DeleteUserDataAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Delete);
                break;
            case IDiscoveryBankService discovery:
                discovery.DeleteUserDataAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Delete);
                break;
            case ISavingsService savings:
                savings.DeleteUserDataAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Delete);
                break;
            case ILoanService loans:
                loans.DeleteUserDataAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Delete);
                break;
            case IBudgetService budget:
                budget.DeleteUserDataAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Delete);
                break;
            case ITransactionCategorizationService categorization:
                categorization.DeleteUserDataAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Delete);
                break;
        }
    }

    private async Task AssertAllDependenciesReceivedExactlyOnce(
        string userId,
        CancellationToken ct)
    {
        await _capitec.Received(1).DeleteUserDataAsync(userId, ct);
        await _discovery.Received(1).DeleteUserDataAsync(userId, ct);
        await _savings.Received(1).DeleteUserDataAsync(userId, ct);
        await _loans.Received(1).DeleteUserDataAsync(userId, ct);
        await _budget.Received(1).DeleteUserDataAsync(userId, ct);
        await _categorization.Received(1).DeleteUserDataAsync(userId, ct);
    }
}
