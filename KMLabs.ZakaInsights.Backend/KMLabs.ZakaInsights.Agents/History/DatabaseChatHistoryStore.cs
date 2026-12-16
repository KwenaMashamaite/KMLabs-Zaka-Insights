using System.Text.Json;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.DataAccess.Chat.Context;
using KMLabs.ZakaInsights.DataAccess.Chat.Entities;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using KMLabs.ZakaInsights.Domain.Settings;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.History
{
    /// <summary>
    /// Stores encrypted, user-owned chat sessions in the application database.
    /// </summary>
    public sealed class DatabaseChatHistoryStore : IChatHistoryStore
    {
        private static readonly JsonSerializerOptions TranscriptSerializerOptions =
            new(JsonSerializerDefaults.Web);

        private readonly ChatDbContext _chatDb;
        private readonly SettingsDbContext _settingsDb;

        /// <summary>
        /// Creates the database-backed chat history store.
        /// </summary>
        /// <param name="chatDb">The chat data context.</param>
        /// <param name="settingsDb">The settings data context containing retention preferences.</param>
        /// <remarks>
        /// Agent messages and customer-visible transcripts are serialized only at this database boundary.
        /// Sensitive columns are encrypted by the configured chat data context.
        /// </remarks>
        public DatabaseChatHistoryStore(ChatDbContext chatDb, SettingsDbContext settingsDb)
        {
            _chatDb = chatDb;
            _settingsDb = settingsDb;
        }

        /// <inheritdoc />
        public bool IsPersistent => true;

        /// <inheritdoc />
        public async Task CreateAsync(
            ChatHistorySessionState session,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            _chatDb.ChatSessions.Add(ToEntity(session));
            await _chatDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<ChatHistorySessionState?> GetAsync(
            string userId,
            string sessionId,
            CancellationToken ct = default)
        {
            await ApplyRetentionAsync(userId, ct);
            var entity = await FindOwnedAsync(userId, sessionId, false, ct);
            return entity == null ? null : ToState(entity);
        }

        /// <inheritdoc />
        public async Task SaveAsync(
            ChatHistorySessionState session,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            var entity = await FindOwnedAsync(session.UserId, session.SessionId, true, ct)
                ?? throw new InvalidOperationException("The chat session is no longer available.");

            entity.Title = session.Title;
            entity.AgentHistoryJson = JsonSerializer.Serialize(
                session.AgentHistory,
                AIJsonUtilities.DefaultOptions);
            entity.TranscriptJson = JsonSerializer.Serialize(
                session.Transcript,
                TranscriptSerializerOptions);
            entity.UpdatedAt = session.UpdatedAt;
            await _chatDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ChatHistorySessionState>> ListAsync(
            string userId,
            CancellationToken ct = default)
        {
            await ApplyRetentionAsync(userId, ct);
            var entities = await _chatDb.ChatSessions
                .AsNoTracking()
                .Where(session => session.UserId == userId)
                .OrderByDescending(session => session.UpdatedAt)
                .ToListAsync(ct);
            return entities.Select(ToState).ToList();
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(
            string userId,
            string sessionId,
            CancellationToken ct = default)
        {
            var entity = await FindOwnedAsync(userId, sessionId, true, ct);
            if (entity == null)
            {
                return false;
            }

            _chatDb.ChatSessions.Remove(entity);
            await _chatDb.SaveChangesAsync(ct);
            return true;
        }

        /// <inheritdoc />
        public Task<int> DeleteByActivityRangeAsync(string userId, DateTime startUtc, DateTime endExclusiveUtc, CancellationToken ct = default)
        {
            return _chatDb.ChatSessions
                .Where(session => session.UserId == userId && session.UpdatedAt >= startUtc &&
                    session.UpdatedAt < endExclusiveUtc)
                .ExecuteDeleteAsync(ct);
        }

        /// <inheritdoc />
        public async Task DeleteExpiredAsync(
            string userId,
            ChatHistoryRetentionPeriod retentionPeriod,
            CancellationToken ct = default)
        {
            var cutoff = GetCutoff(retentionPeriod, DateTime.UtcNow);
            if (!cutoff.HasValue)
            {
                return;
            }

            await _chatDb.ChatSessions
                .Where(session => session.UserId == userId && session.UpdatedAt < cutoff.Value)
                .ExecuteDeleteAsync(ct);
        }

        /// <inheritdoc />
        public async Task DeleteAllExpiredAsync(CancellationToken ct = default)
        {
            var policies = await _settingsDb.UserSettings
                .AsNoTracking()
                .Where(settings =>
                    settings.ChatHistoryRetentionPeriod != ChatHistoryRetentionPeriod.Never)
                .Select(settings => new
                {
                    settings.UserId,
                    settings.ChatHistoryRetentionPeriod
                })
                .ToListAsync(ct);
            var now = DateTime.UtcNow;

            foreach (var policy in policies)
            {
                var cutoff = GetCutoff(policy.ChatHistoryRetentionPeriod, now);
                if (cutoff.HasValue)
                {
                    await _chatDb.ChatSessions
                        .Where(session =>
                            session.UserId == policy.UserId &&
                            session.UpdatedAt < cutoff.Value)
                        .ExecuteDeleteAsync(ct);
                }
            }
        }

        private async Task ApplyRetentionAsync(string userId, CancellationToken ct)
        {
            var retentionPeriod = await _settingsDb.UserSettings
                .AsNoTracking()
                .Where(settings => settings.UserId == userId)
                .Select(settings =>
                    (ChatHistoryRetentionPeriod?)settings.ChatHistoryRetentionPeriod)
                .FirstOrDefaultAsync(ct) ?? ChatHistoryRetentionPeriod.Never;
            await DeleteExpiredAsync(userId, retentionPeriod, ct);
        }

        private async Task<ChatSession?> FindOwnedAsync(
            string userId,
            string sessionId,
            bool tracking,
            CancellationToken ct)
        {
            var query = tracking
                ? _chatDb.ChatSessions.AsQueryable()
                : _chatDb.ChatSessions.AsNoTracking();
            var entity = await query.FirstOrDefaultAsync(
                session => session.Id == sessionId,
                ct);
            if (entity != null && !string.Equals(entity.UserId, userId, StringComparison.Ordinal))
            {
                throw new UnauthorizedAccessException(
                    "The chat session is not available for this user.");
            }

            return entity;
        }

        private static ChatSession ToEntity(ChatHistorySessionState session)
        {
            return new ChatSession
            {
                Id = session.SessionId,
                UserId = session.UserId,
                Title = session.Title,
                AgentHistoryJson = JsonSerializer.Serialize(
                    session.AgentHistory,
                    AIJsonUtilities.DefaultOptions),
                TranscriptJson = JsonSerializer.Serialize(
                    session.Transcript,
                    TranscriptSerializerOptions),
                CreatedAt = session.CreatedAt,
                UpdatedAt = session.UpdatedAt
            };
        }

        private static ChatHistorySessionState ToState(ChatSession entity)
        {
            return new ChatHistorySessionState
            {
                SessionId = entity.Id,
                UserId = entity.UserId,
                Title = entity.Title,
                AgentHistory = JsonSerializer.Deserialize<List<ChatMessage>>(
                    entity.AgentHistoryJson,
                    AIJsonUtilities.DefaultOptions) ?? [],
                Transcript = JsonSerializer.Deserialize<List<AgentChatHistoryMessage>>(
                    entity.TranscriptJson,
                    TranscriptSerializerOptions) ?? [],
                CreatedAt = entity.CreatedAt,
                UpdatedAt = entity.UpdatedAt
            };
        }

        private static DateTime? GetCutoff(
            ChatHistoryRetentionPeriod retentionPeriod,
            DateTime now)
        {
            return retentionPeriod switch
            {
                ChatHistoryRetentionPeriod.Never => null,
                ChatHistoryRetentionPeriod.TwentyFourHours => now.AddHours(-24),
                ChatHistoryRetentionPeriod.OneWeek => now.AddDays(-7),
                ChatHistoryRetentionPeriod.OneMonth => now.AddMonths(-1),
                _ => throw new InvalidOperationException(
                    "Select a valid chat history duration.")
            };
        }
    }
}
