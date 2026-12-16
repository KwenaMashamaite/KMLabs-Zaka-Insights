using System.Collections.Concurrent;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Domain.Settings;

namespace KMLabs.ZakaInsights.Agents.History
{
    /// <summary>
    /// Stores user-owned chat sessions for the lifetime of the server process.
    /// </summary>
    public sealed class InMemoryChatHistoryStore : IChatHistoryStore
    {
        private readonly ConcurrentDictionary<string, ChatHistorySessionState> _sessions = new();

        /// <inheritdoc />
        public bool IsPersistent => false;

        /// <inheritdoc />
        public Task CreateAsync(ChatHistorySessionState session, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            ct.ThrowIfCancellationRequested();
            if (!_sessions.TryAdd(session.SessionId, session))
            {
                throw new InvalidOperationException("The chat session already exists.");
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<ChatHistorySessionState?> GetAsync(
            string userId,
            string sessionId,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            if (!_sessions.TryGetValue(sessionId, out var session))
            {
                return Task.FromResult<ChatHistorySessionState?>(null);
            }

            EnsureOwner(session, userId);
            return Task.FromResult<ChatHistorySessionState?>(session);
        }

        /// <inheritdoc />
        public Task SaveAsync(ChatHistorySessionState session, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            ct.ThrowIfCancellationRequested();
            if (!_sessions.TryGetValue(session.SessionId, out var existing))
            {
                throw new InvalidOperationException("The chat session is no longer available.");
            }

            EnsureOwner(existing, session.UserId);
            _sessions[session.SessionId] = session;
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<ChatHistorySessionState>> ListAsync(
            string userId,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            IReadOnlyList<ChatHistorySessionState> sessions = _sessions.Values
                .Where(session => session.UserId == userId)
                .OrderByDescending(session => session.UpdatedAt)
                .ToList();
            return Task.FromResult(sessions);
        }

        /// <inheritdoc />
        public Task<bool> DeleteAsync(
            string userId,
            string sessionId,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            if (!_sessions.TryGetValue(sessionId, out var session))
            {
                return Task.FromResult(false);
            }

            EnsureOwner(session, userId);
            return Task.FromResult(_sessions.TryRemove(sessionId, out _));
        }

        /// <inheritdoc />
        public Task<int> DeleteByActivityRangeAsync(string userId, DateTime startUtc, DateTime endExclusiveUtc, CancellationToken ct = default)
        {
            throw new InvalidOperationException("Retained chat history is unavailable.");
        }

        /// <inheritdoc />
        public Task DeleteExpiredAsync(
            string userId,
            ChatHistoryRetentionPeriod retentionPeriod,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task DeleteAllExpiredAsync(CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }

        private static void EnsureOwner(ChatHistorySessionState session, string userId)
        {
            if (!string.Equals(session.UserId, userId, StringComparison.Ordinal))
            {
                throw new UnauthorizedAccessException(
                    "The chat session is not available for this user.");
            }
        }
    }
}
