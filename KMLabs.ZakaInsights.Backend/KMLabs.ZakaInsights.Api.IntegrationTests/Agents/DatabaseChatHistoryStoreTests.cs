using KMLabs.ZakaInsights.Agents.History;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.DataAccess.Chat.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Entities;
using KMLabs.ZakaInsights.Domain.Settings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class DatabaseChatHistoryStoreTests
{
    private SqliteConnection _settingsConnection = null!;
    private SqliteConnection _chatConnection = null!;
    private SettingsDbContext _settingsDb = null!;
    private ChatDbContext _chatDb = null!;
    private DatabaseChatHistoryStore _store = null!;

    [SetUp]
    public async Task SetUp()
    {
        _settingsConnection = new SqliteConnection("Data Source=:memory:");
        _chatConnection = new SqliteConnection("Data Source=:memory:");
        await _settingsConnection.OpenAsync();
        await _chatConnection.OpenAsync();
        var encryptor = new PlaintextTestDataEncryptor();
        _settingsDb = new SettingsDbContext(
            new DbContextOptionsBuilder<SettingsDbContext>()
                .UseSqlite(_settingsConnection)
                .Options,
            encryptor);
        _chatDb = new ChatDbContext(
            new DbContextOptionsBuilder<ChatDbContext>()
                .UseSqlite(_chatConnection)
                .Options,
            encryptor);
        await _settingsDb.Database.EnsureCreatedAsync();
        await _chatDb.Database.EnsureCreatedAsync();
        _store = new DatabaseChatHistoryStore(_chatDb, _settingsDb);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _chatDb.DisposeAsync();
        await _settingsDb.DisposeAsync();
        await _chatConnection.DisposeAsync();
        await _settingsConnection.DisposeAsync();
    }

    [Test]
    public async Task CreateAndGetAsync_OwnerRequestsSession_PreservesCompleteTypedState()
    {
        var session = CreateSession(
            "session-a",
            "user-a",
            DateTime.UtcNow,
            "September spending");

        await _store.CreateAsync(session);
        _chatDb.ChangeTracker.Clear();
        var restored = await _store.GetAsync("user-a", "session-a");

        Assert.Multiple(() =>
        {
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored!.SessionId, Is.EqualTo(session.SessionId));
            Assert.That(restored.UserId, Is.EqualTo(session.UserId));
            Assert.That(restored.Title, Is.EqualTo(session.Title));
            Assert.That(restored.AgentHistory, Has.Count.EqualTo(1));
            Assert.That(restored.AgentHistory[0].Role, Is.EqualTo(ChatRole.User));
            Assert.That(restored.AgentHistory[0].Text, Is.EqualTo("Show my spending"));
            Assert.That(restored.Transcript, Is.Empty);
            Assert.That(restored.CreatedAt, Is.EqualTo(session.CreatedAt));
            Assert.That(restored.UpdatedAt, Is.EqualTo(session.UpdatedAt));
        });
    }

    [Test]
    public async Task GetAsync_DifferentUserRequestsSession_RejectsAccess()
    {
        await _store.CreateAsync(CreateSession(
            "session-a",
            "user-a",
            DateTime.UtcNow,
            "Private finances"));

        var exception = Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await _store.GetAsync("user-b", "session-a"));

        Assert.That(
            exception!.Message,
            Is.EqualTo("The chat session is not available for this user."));
    }

    [Test]
    public async Task DeleteByActivityRangeAsync_FiltersBothUtcBoundsAndOwner_AndReturnsActualCount()
    {
        var start = new DateTime(2026, 3, 8, 8, 0, 0, DateTimeKind.Utc);
        var end = start.AddHours(23);
        await _store.CreateAsync(CreateSession("before", "user-a", start.AddTicks(-1), "Before"));
        await _store.CreateAsync(CreateSession("at-start", "user-a", start, "First"));
        await _store.CreateAsync(CreateSession("inside", "user-a", end.AddMinutes(-1), "Last"));
        await _store.CreateAsync(CreateSession("at-end", "user-a", end, "Outside"));
        await _store.CreateAsync(CreateSession("other-owner", "user-b", start, "Other owner"));
        _chatDb.ChangeTracker.Clear();

        Assert.That(await _store.DeleteByActivityRangeAsync("user-a", start, end), Is.EqualTo(2));
        Assert.That(await _store.DeleteByActivityRangeAsync("user-a", start, end), Is.Zero);
        Assert.That((await _store.ListAsync("user-a")).Select(x => x.SessionId), Is.EquivalentTo(new[] { "before", "at-end" }));
        Assert.That((await _store.ListAsync("user-b")).Select(x => x.SessionId), Is.EqualTo(new[] { "other-owner" }));
    }

    [Test]
    public async Task ListAsync_WithRetentionPreference_DeletesExpiredSessionsOnly()
    {
        const string userId = "user-a";
        _settingsDb.UserSettings.Add(new UserSettings
        {
            UserId = userId,
            ChatHistoryRetentionPeriod = ChatHistoryRetentionPeriod.TwentyFourHours
        });
        await _settingsDb.SaveChangesAsync();
        await _store.CreateAsync(CreateSession(
            "expired",
            userId,
            DateTime.UtcNow.AddDays(-2),
            "Expired chat"));
        await _store.CreateAsync(CreateSession(
            "current",
            userId,
            DateTime.UtcNow.AddHours(-2),
            "Current chat"));

        var sessions = await _store.ListAsync(userId);

        _chatDb.ChangeTracker.Clear();
        var storedIds = await _chatDb.ChatSessions
            .OrderBy(session => session.Id)
            .Select(session => session.Id)
            .ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(sessions.Select(session => session.SessionId), Is.EqualTo(["current"]));
            Assert.That(storedIds, Is.EqualTo(["current"]));
        });
    }

    private static ChatHistorySessionState CreateSession(
        string sessionId,
        string userId,
        DateTime updatedAt,
        string title)
    {
        return new ChatHistorySessionState
        {
            SessionId = sessionId,
            UserId = userId,
            Title = title,
            AgentHistory = [new ChatMessage(ChatRole.User, "Show my spending")],
            CreatedAt = updatedAt,
            UpdatedAt = updatedAt
        };
    }
}
