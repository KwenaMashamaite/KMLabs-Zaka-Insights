using KMLabs.ZakaInsights.Agents.Agents;
using KMLabs.ZakaInsights.Agents.History;
using KMLabs.ZakaInsights.Agents.Interfaces;
using Microsoft.Extensions.Logging;
using System.Runtime.CompilerServices;

namespace KMLabs.ZakaInsights.Agents.Services
{
    /// <summary>
    /// Runs the financial insights agent and streams the response back to the caller.
    /// The session ID is emitted as the final item in the stream using the sentinel
    /// format <c>[SESSION:&lt;id&gt;]</c> so the caller can persist it for the next turn.
    /// </summary>
    public sealed class AgentRunnerService : IFinancialInsightsAgent
    {
        public const string SessionIdPrefix = "[SESSION:";
        public const string SessionIdSuffix = "]";

        private readonly FinancialInsightsAgentFactory _agentFactory;
        private readonly SessionChatHistoryProvider _historyProvider;
        private readonly ILogger<AgentRunnerService> _logger;

        public AgentRunnerService(
            FinancialInsightsAgentFactory agentFactory,
            SessionChatHistoryProvider historyProvider,
            ILogger<AgentRunnerService> logger)
        {
            _agentFactory = agentFactory;
            _historyProvider = historyProvider;
            _logger = logger;
        }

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
