using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Domain.Settings;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.History
{
    /// <inheritdoc />
    public sealed class ChatHistoryService : IChatHistoryService
    {
        private readonly IChatHistoryStore _store;

        /// <summary>
        /// Creates the chat history service over the configured storage abstraction.
        /// </summary>
        /// <param name="store">The configured chat history store.</param>
        /// <remarks>
        /// Conversation behavior remains identical for in-memory and database-backed storage;
        /// only the selected <see cref="IChatHistoryStore"/> controls durability.
        /// </remarks>
        public ChatHistoryService(IChatHistoryStore store)
        {
            _store = store;
        }

        /// <inheritdoc />
        public bool PersistentStorageEnabled => _store.IsPersistent;

        /// <inheritdoc />
        public async Task<string> CreateAsync(string userId, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
            var now = DateTime.UtcNow;
            var session = new ChatHistorySessionState
            {
                SessionId = Guid.NewGuid().ToString("N"),
                UserId = userId,
                Title = "New conversation",
                CreatedAt = now,
                UpdatedAt = now
            };

            await _store.CreateAsync(session, ct);
            return session.SessionId;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ChatMessage>?> ReadAsync(
            string userId,
            string sessionId,
            CancellationToken ct = default)
        {
            ValidateOwnerAndSession(userId, sessionId);
            var session = await _store.GetAsync(userId, sessionId, ct);
            return session?.AgentHistory;
        }

        /// <inheritdoc />
        public async Task AppendAsync(
            string userId,
            string sessionId,
            IEnumerable<ChatMessage> messages,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(messages);
            var session = await GetRequiredSessionAsync(userId, sessionId, ct);
            var history = session.AgentHistory.ToList();
            history.AddRange(messages);

            await _store.SaveAsync(
                session with
                {
                    AgentHistory = history,
                    UpdatedAt = DateTime.UtcNow
                },
                ct);
        }

        /// <inheritdoc />
        public async Task AppendTranscriptTurnAsync(
            string userId,
            string sessionId,
            string prompt,
            IReadOnlyList<AgentChatImage> images,
            FinancialChatResponse response,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(images);
            ArgumentNullException.ThrowIfNull(response);
            var session = await GetRequiredSessionAsync(userId, sessionId, ct);
            var transcript = session.Transcript.ToList();

            transcript.Add(new AgentChatHistoryMessage
            {
                IsUser = true,
                Text = prompt,
                Images = images
            });
            transcript.Add(new AgentChatHistoryMessage
            {
                IsUser = false,
                Response = response
            });

            await _store.SaveAsync(
                session with
                {
                    Title = transcript.Count == 2
                        ? CreateTitle(prompt, images.Count > 0)
                        : session.Title,
                    Transcript = transcript,
                    UpdatedAt = DateTime.UtcNow
                },
                ct);
        }

        /// <inheritdoc />
        public async Task AppendAssistantTranscriptAsync(
            string userId, string sessionId, FinancialChatResponse response, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(response);
            var session = await GetRequiredSessionAsync(userId, sessionId, ct);
            var transcript = session.Transcript.Append(new AgentChatHistoryMessage
            {
                IsUser = false,
                Response = response
            }).ToArray();

            await _store.SaveAsync(session with { Transcript = transcript, UpdatedAt = DateTime.UtcNow }, ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<AgentChatSessionSummary>> ListAsync(
            string userId,
            CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
            if (!PersistentStorageEnabled)
            {
                return [];
            }

            var sessions = await _store.ListAsync(userId, ct);
            return sessions
                .Select(session => new AgentChatSessionSummary
                {
                    SessionId = session.SessionId,
                    Title = session.Title,
                    UpdatedAt = session.UpdatedAt
                })
                .ToList();
        }

        /// <inheritdoc />
        public async Task<AgentChatSession?> GetTranscriptAsync(
            string userId,
            string sessionId,
            CancellationToken ct = default)
        {
            ValidateOwnerAndSession(userId, sessionId);
            if (!PersistentStorageEnabled)
            {
                return null;
            }

            var session = await _store.GetAsync(userId, sessionId, ct);
            if (session == null)
            {
                return null;
            }

            return new AgentChatSession
            {
                SessionId = session.SessionId,
                Title = session.Title,
                UpdatedAt = session.UpdatedAt,
                Messages = session.Transcript
            };
        }

        /// <inheritdoc />
        public async Task<bool> UpdateTitleAsync(
            string userId,
            string sessionId,
            string title,
            CancellationToken ct = default)
        {
            ValidateOwnerAndSession(userId, sessionId);
            var normalizedTitle = title?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedTitle) || normalizedTitle.Length > 70)
            {
                throw new ArgumentException(
                    "Enter a chat title between 1 and 70 characters.",
                    nameof(title));
            }

            if (!PersistentStorageEnabled)
            {
                return false;
            }

            var session = await _store.GetAsync(userId, sessionId, ct);
            if (session == null)
            {
                return false;
            }

            await _store.SaveAsync(
                session with
                {
                    Title = normalizedTitle,
                    UpdatedAt = DateTime.UtcNow
                },
                ct);
            return true;
        }

        /// <inheritdoc />
        public Task<bool> DeleteAsync(
            string userId,
            string sessionId,
            CancellationToken ct = default)
        {
            ValidateOwnerAndSession(userId, sessionId);
            return _store.DeleteAsync(userId, sessionId, ct);
        }

        /// <inheritdoc />
        public Task<int> DeleteByActivityRangeAsync(string userId, DateTime startUtc, DateTime endExclusiveUtc, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
            if (!_store.IsPersistent)
            {
                throw new InvalidOperationException("Retained chat history is unavailable.");
            }

            if (startUtc.Kind != DateTimeKind.Utc || endExclusiveUtc.Kind != DateTimeKind.Utc || endExclusiveUtc <= startUtc)
            {
                throw new ArgumentException("The activity interval must be a valid UTC range.");
            }

            return _store.DeleteByActivityRangeAsync(userId, startUtc, endExclusiveUtc, ct);
        }

        /// <inheritdoc />
        public Task DeleteExpiredAsync(
            string userId,
            ChatHistoryRetentionPeriod retentionPeriod,
            CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
            return _store.DeleteExpiredAsync(userId, retentionPeriod, ct);
        }

        /// <inheritdoc />
        public Task DeleteAllExpiredAsync(CancellationToken ct = default)
        {
            return _store.DeleteAllExpiredAsync(ct);
        }

        private async Task<ChatHistorySessionState> GetRequiredSessionAsync(
            string userId,
            string sessionId,
            CancellationToken ct)
        {
            ValidateOwnerAndSession(userId, sessionId);
            return await _store.GetAsync(userId, sessionId, ct)
                ?? throw new InvalidOperationException("The chat session is no longer available.");
        }

        private static void ValidateOwnerAndSession(string userId, string sessionId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
            ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        }

        private static string CreateTitle(string prompt, bool hasImages)
        {
            var normalized = string.Join(
                ' ',
                prompt.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            if (string.IsNullOrWhiteSpace(normalized))
            {
                return hasImages ? "Image conversation" : "New conversation";
            }

            return normalized.Length <= 70
                ? normalized
                : $"{normalized[..69].TrimEnd()}…";
        }
    }
}
