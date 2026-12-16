using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.DataAccess.Chat.Context;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.History;

/// <summary>
/// Stores an encrypted context checkpoint with the owned session, but never updates history, title or retention time.
/// </summary>
public sealed class ChatContextCheckpointStore : IChatContextCheckpointStore
{
    private readonly ChatDbContext _db;
    private readonly IChatHistoryStore _history;

    /// <summary>Creates the optional checkpoint store.</summary>
    /// <param name="db">The encrypted chat data context.</param>
    /// <param name="history">The configured conversation storage mode.</param>
    public ChatContextCheckpointStore(ChatDbContext db, IChatHistoryStore history)
    {
        _db = db;
        _history = history;
    }

    /// <inheritdoc />
    public bool IsPersistent => _history.IsPersistent;

    /// <inheritdoc />
    public async Task<ChatContextCheckpointState?> ReadAsync(string ownerUserId, string sessionId, CancellationToken ct)
    {
        if (!IsPersistent)
        {
            return null;
        }

        var row = await _db.ChatSessions
            .AsNoTracking()
            .Where(session => session.Id == sessionId && session.UserId == ownerUserId)
            .Select(session => new { session.ContextCheckpointJson, session.ContextCheckpointRevision })
            .SingleOrDefaultAsync(ct);
        if (row is null)
        {
            return null;
        }

        ChatContextCheckpoint? checkpoint = null;
        if (row.ContextCheckpointJson is { Length: > 0 and <= 16_384 } json)
        {
            try
            {
                checkpoint = JsonSerializer.Deserialize<ChatContextCheckpoint>(json, JsonSerializerOptions.Web);
            }
            catch (JsonException)
            {
                // Invalid or obsolete recap data can be safely rebuilt from owned history.
            }
        }

        return new ChatContextCheckpointState(row.ContextCheckpointRevision, checkpoint);
    }

    /// <inheritdoc />
    public async Task<bool> TrySaveAsync(
        string ownerUserId, string sessionId, long expectedRevision, ChatContextCheckpoint checkpoint, CancellationToken ct)
    {
        if (!IsPersistent || expectedRevision < 0 || expectedRevision == long.MaxValue ||
            string.IsNullOrEmpty(checkpoint.Summary) || checkpoint.Summary.Length > 4096)
        {
            return false;
        }

        var json = JsonSerializer.Serialize(checkpoint, JsonSerializerOptions.Web);
        if (json.Length > 16_384)
        {
            return false;
        }

        var count = await _db.ChatSessions
            .Where(session => session.Id == sessionId && session.UserId == ownerUserId &&
                session.ContextCheckpointRevision == expectedRevision)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(session => session.ContextCheckpointJson, json)
                .SetProperty(session => session.ContextCheckpointRevision, expectedRevision + 1), ct);
        return count == 1;
    }
}
