using KMLabs.ZakaInsights.Agents.Agents;
using KMLabs.ZakaInsights.Agents.History;
using KMLabs.ZakaInsights.Agents.Interfaces;
using Microsoft.Extensions.Logging;
using System.Runtime.CompilerServices;

namespace KMLabs.ZakaInsights.Agents.Services
{
    /// <inheritdoc />
    public sealed class AgentRunnerService : IFinancialInsightsAgent
    {
        /// <summary>
        /// Prefix used to identify a streamed session identifier.
        /// </summary>
        public const string SessionIdPrefix = "[SESSION:";

        /// <summary>
        /// Suffix used to identify a streamed session identifier.
        /// </summary>
        public const string SessionIdSuffix = "]";

        private readonly FinancialInsightsAgentFactory _agentFactory;
        private readonly SessionChatHistoryProvider _historyProvider;
        private readonly ILogger<AgentRunnerService> _logger;

        /// <summary>
        /// Creates a new agent runner service.
        /// </summary>
        /// <param name="agentFactory">The factory that creates financial insights agents.</param>
        /// <param name="historyProvider">The provider that restores and stores session history.</param>
        /// <param name="logger">The logger used for agent run diagnostics.</param>
        public AgentRunnerService(
            FinancialInsightsAgentFactory agentFactory,
            SessionChatHistoryProvider historyProvider,
            ILogger<AgentRunnerService> logger)
        {
            _agentFactory = agentFactory;
            _historyProvider = historyProvider;
            _logger = logger;
        }

        /// <inheritdoc />
        public async IAsyncEnumerable<string> StreamAsync(
            string message,
            string? sessionId,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            var isNewSession = string.IsNullOrWhiteSpace(sessionId);

            _logger.LogInformation(
                "Agent run started. SessionId={SessionId} IsNewSession={IsNewSession}",
                sessionId ?? "(new)",
                isNewSession);

            var agent = _agentFactory.Create();
            var session = await agent.CreateSessionAsync(cancellationToken: ct);

            if (!isNewSession)
            {
                _logger.LogDebug("Restoring existing session {SessionId}.", sessionId);
                _historyProvider.RestoreSession(session, sessionId!);
            }

            var chunkCount = 0;

            _logger.LogDebug("Sending message to agent. MessageLength={Length}", message.Length);

            await foreach (var update in agent.RunStreamingAsync(message, session, cancellationToken: ct))
            {
                var text = update.Text;
                if (!string.IsNullOrEmpty(text))
                {
                    chunkCount++;
                    yield return text;
                }
            }

            var resolvedSessionId = _historyProvider.GetSessionId(session);

            _logger.LogInformation(
                "Agent run completed. SessionId={SessionId} ChunksEmitted={ChunkCount}",
                resolvedSessionId,
                chunkCount);

            yield return $"{SessionIdPrefix}{resolvedSessionId}{SessionIdSuffix}";
        }
    }
}
