using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using System.Collections.Concurrent;
using System.Text.Json.Serialization;

namespace KMLabs.ZakaInsights.Agents.History
{
    /// <summary>
    /// An in-memory, per-session chat history provider.
    /// Each session is identified by a stable string key that the caller
    /// can persist and pass back to resume a conversation.
    /// </summary>
    public sealed class SessionChatHistoryProvider : ChatHistoryProvider
    {
        private readonly ConcurrentDictionary<string, List<ChatMessage>> _store = new();
        private readonly ProviderSessionState<SessionState> _sessionState;

        public SessionChatHistoryProvider()
        {
            _sessionState = new ProviderSessionState<SessionState>(
                stateInitializer: _ => new SessionState(Guid.NewGuid().ToString("N")),
                stateKey: nameof(SessionChatHistoryProvider));
        }

        /// <summary>
        /// Returns the stable session ID for the given agent session.
        /// </summary>
        public string GetSessionId(AgentSession session) =>
            _sessionState.GetOrInitializeState(session).SessionId;

        /// <summary>
        /// Restores a prior session so an existing conversation can be resumed.
        /// </summary>
        public void RestoreSession(AgentSession session, string sessionId)
        {
            _sessionState.SaveState(session, new SessionState(sessionId));
        }

        protected override ValueTask<IEnumerable<ChatMessage>> ProvideChatHistoryAsync(
            InvokingContext context,
            CancellationToken cancellationToken = default)
        {
            var state = _sessionState.GetOrInitializeState(context.Session);
            var messages = _store.GetValueOrDefault(state.SessionId) ?? [];
            return new(messages.AsEnumerable());
        }

        protected override ValueTask StoreChatHistoryAsync(
            InvokedContext context,
            CancellationToken cancellationToken = default)
        {
            var state = _sessionState.GetOrInitializeState(context.Session);
            var messages = _store.GetOrAdd(state.SessionId, _ => []);

            var newMessages = context.RequestMessages.Concat(context.ResponseMessages ?? []);
            messages.AddRange(newMessages);

            _sessionState.SaveState(context.Session, state);
            return default;
        }

        public sealed class SessionState(string sessionId)
        {
            [JsonPropertyName("sessionId")]
            public string SessionId { get; } = sessionId;
        }
    }
}
