using Microsoft.Extensions.AI;
using System.Collections.Concurrent;

namespace KMLabs.ZakaInsights.Agents.History
{
    /// <summary>
    /// Stores agent conversation history and enforces ownership by authenticated user.
    /// </summary>
    public sealed class UserChatSessionStore
    {
        private readonly ConcurrentDictionary<string, StoredSession> _sessions = new();

        /// <summary>
        /// Creates an empty conversation owned by the supplied user.
        /// </summary>
        /// <param name="userId">The authenticated user's account identifier.</param>
        /// <returns>The opaque identifier for the new conversation.</returns>
        public string Create(string userId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            while (true)
            {
                var sessionId = Guid.NewGuid().ToString("N");
                if (_sessions.TryAdd(sessionId, new StoredSession(userId)))
                {
                    return sessionId;
                }
            }
        }

        /// <summary>
        /// Reads a conversation when it exists and belongs to the supplied user.
        /// </summary>
        /// <param name="userId">The authenticated user's account identifier.</param>
        /// <param name="sessionId">The opaque conversation identifier.</param>
        /// <param name="messages">A stable snapshot of the stored messages when found.</param>
        /// <returns><see langword="true"/> when the owned conversation exists; otherwise <see langword="false"/>.</returns>
        /// <exception cref="UnauthorizedAccessException">The conversation belongs to another user.</exception>
        public bool TryRead(
            string userId,
            string sessionId,
            out IReadOnlyList<ChatMessage> messages)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
            ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

            if (!_sessions.TryGetValue(sessionId, out var session))
            {
                messages = [];
                return false;
            }

            EnsureOwner(session, userId);

            lock (session.SyncRoot)
            {
                messages = session.Messages.ToArray();
            }

            return true;
        }

        /// <summary>
        /// Adds messages to an existing conversation owned by the supplied user.
        /// </summary>
        /// <param name="userId">The authenticated user's account identifier.</param>
        /// <param name="sessionId">The opaque conversation identifier.</param>
        /// <param name="messages">The messages to append in conversation order.</param>
        /// <exception cref="InvalidOperationException">The conversation no longer exists.</exception>
        /// <exception cref="UnauthorizedAccessException">The conversation belongs to another user.</exception>
        public void Append(
            string userId,
            string sessionId,
            IEnumerable<ChatMessage> messages)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
            ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
            ArgumentNullException.ThrowIfNull(messages);

            if (!_sessions.TryGetValue(sessionId, out var session))
            {
                throw new InvalidOperationException("The chat session is no longer available.");
            }

            EnsureOwner(session, userId);

            lock (session.SyncRoot)
            {
                session.Messages.AddRange(messages);
            }
        }

        private static void EnsureOwner(StoredSession session, string userId)
        {
            if (!string.Equals(session.UserId, userId, StringComparison.Ordinal))
            {
                throw new UnauthorizedAccessException("The chat session is not available for this user.");
            }
        }

        private sealed class StoredSession(string userId)
        {
            internal string UserId { get; } = userId;
            internal object SyncRoot { get; } = new();
            internal List<ChatMessage> Messages { get; } = [];
        }
    }
}
