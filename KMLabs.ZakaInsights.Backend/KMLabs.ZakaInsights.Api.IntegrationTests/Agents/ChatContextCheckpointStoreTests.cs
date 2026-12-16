using KMLabs.ZakaInsights.Agents.History;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.DataAccess.Chat.Context;
using KMLabs.ZakaInsights.DataAccess.Chat.Entities;
using KMLabs.ZakaInsights.DataAccess.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

/// <summary>Verifies optimistic checkpoint storage, ownership, encryption and session deletion.</summary>
public sealed class ChatContextCheckpointStoreTests
{
    [Test]
    public async Task TrySaveAsync_SyntheticCheckpoint_IsEncryptedOwnerScopedAndCannotBeResurrected()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ChatDbContext>().UseSqlite(connection).Options;
        await using var db = new ChatDbContext(options, CreateEncryptor());
        await db.Database.EnsureCreatedAsync();
        var now = new DateTime(2026, 9, 1, 10, 0, 0, DateTimeKind.Utc);
        db.ChatSessions.Add(new ChatSession
        {
            Id = "synthetic-session",
            UserId = "owner-a",
            Title = "Synthetic chat",
            AgentHistoryJson = "[{\"role\":\"user\"}]",
            TranscriptJson = "[{\"isUser\":true}]",
            CreatedAt = now,
            UpdatedAt = now
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var history = Substitute.For<IChatHistoryStore>();
        history.IsPersistent.Returns(true);
        var store = new ChatContextCheckpointStore(db, history);
        var sample = new ChatContextCheckpoint("digest", 300, "Synthetic exact amount R1,234.56");

        Assert.That(await store.ReadAsync("owner-b", "synthetic-session", CancellationToken.None), Is.Null);
        Assert.That(await store.TrySaveAsync("owner-b", "synthetic-session", 0, sample, CancellationToken.None), Is.False);
        Assert.That(await store.TrySaveAsync("owner-a", "synthetic-session", 0, sample, CancellationToken.None), Is.True);
        Assert.That(await store.TrySaveAsync("owner-a", "synthetic-session", 0, sample, CancellationToken.None), Is.False);
        var owned = await store.ReadAsync("owner-a", "synthetic-session", CancellationToken.None);
        var original = await db.ChatSessions.AsNoTracking().SingleAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT ContextCheckpointJson FROM ChatSessions";
        var raw = await command.ExecuteScalarAsync() as string;

        Assert.Multiple(() =>
        {
            Assert.That(raw, Does.StartWith("zakaenc:v1:").And.Not.Contain("R1,234.56"));
            Assert.That(owned?.Revision, Is.EqualTo(1));
            Assert.That(owned?.Checkpoint, Is.EqualTo(sample));
            Assert.That(original.AgentHistoryJson, Is.EqualTo("[{\"role\":\"user\"}]"));
            Assert.That(original.TranscriptJson, Is.EqualTo("[{\"isUser\":true}]"));
            Assert.That(original.UpdatedAt, Is.EqualTo(now));
        });

        await db.ChatSessions.Where(x => x.Id == "synthetic-session").ExecuteDeleteAsync();
        Assert.That(await store.ReadAsync("owner-a", "synthetic-session", CancellationToken.None), Is.Null);
        Assert.That(await store.TrySaveAsync("owner-a", "synthetic-session", 1, sample, CancellationToken.None), Is.False);
    }

    [Test]
    public void ChatDbContextSnapshot_CheckpointMigration_MatchesTheRuntimeModel()
    {
        var options = new DbContextOptionsBuilder<ChatDbContext>()
            .UseNpgsql("Host=127.0.0.1;Database=unused;Username=unused").Options;
        using var db = new ChatDbContext(options, CreateEncryptor());

        Assert.That(db.Database.HasPendingModelChanges(), Is.False);
    }

    private static AesGcmDataEncryptor CreateEncryptor()
    {
        return new AesGcmDataEncryptor(new DataEncryptionOptions
        {
            Enabled = true,
            ActiveKeyId = "test",
            Keys = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["test"] = Convert.ToBase64String(new byte[32])
            }
        });
    }
}
