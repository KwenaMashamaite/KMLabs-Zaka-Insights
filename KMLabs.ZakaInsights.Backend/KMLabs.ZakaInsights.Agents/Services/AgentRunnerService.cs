using KMLabs.ZakaInsights.Agents.Options;
using Microsoft.Extensions.Options;
using KMLabs.ZakaInsights.Agents.Agents;
using KMLabs.ZakaInsights.Agents.Approvals;
using KMLabs.ZakaInsights.Agents.History;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KMLabs.ZakaInsights.Agents.Services
{
    /// <inheritdoc />
    public sealed class AgentRunnerService : IFinancialInsightsAgent
    {
        private static readonly JsonSerializerOptions ResponseSerializerOptions = CreateSerializerOptions();

        private readonly ZakaInsightsAgentFactory _agentFactory;
        private readonly SessionChatHistoryProvider _historyProvider;
        private readonly ICurrentUserContext _currentUser;
        private readonly FinancialChatActivity _activity;
        private readonly FinancialToolOutcomeTracker _toolOutcomes;
        private readonly FinancialChatWriteApprovalService _approvals;
        private readonly PublicWebSearch _publicWebSearch;
        private readonly FinancialChatExecutionSelection _executionSelection;
        private readonly FinancialChatIdentity _assistantIdentity;
        private readonly ILogger<AgentRunnerService> _logger;

        /// <summary>
        /// Creates a new agent runner service.
        /// </summary>
        /// <param name="agentFactory">The factory that creates the customer-facing ZakaInsights coordinator.</param>
        /// <param name="historyProvider">The provider that restores and stores session history.</param>
        /// <param name="currentUser">The authenticated owner of the conversation.</param>
        /// <param name="activity">Publishes safe progress for the current request.</param>
        /// <param name="toolOutcomes">Prevents incomplete tool results from appearing as verified answers.</param>
        /// <param name="approvals">Tracks a trusted approval proposed during this turn.</param>
        /// <param name="logger">The logger used for agent run diagnostics.</param>
        /// <param name="publicWebSearch">The isolated public-only search runner.</param>
        /// <param name="executionSelection">Loads the currently validated interactive provider choice.</param>
        /// <param name="agentOptions">The host-managed assistant identity.</param>
        public AgentRunnerService(
            ZakaInsightsAgentFactory agentFactory,
            SessionChatHistoryProvider historyProvider,
            ICurrentUserContext currentUser,
            FinancialChatActivity activity,
            FinancialToolOutcomeTracker toolOutcomes,
            ILogger<AgentRunnerService> logger,
            FinancialChatWriteApprovalService approvals,
            PublicWebSearch publicWebSearch,
            FinancialChatExecutionSelection executionSelection,
            IOptions<AgentOptions> agentOptions)
        {
            _agentFactory = agentFactory;
            _historyProvider = historyProvider;
            _currentUser = currentUser;
            _activity = activity;
            _toolOutcomes = toolOutcomes;
            _logger = logger;
            _approvals = approvals;
            _publicWebSearch = publicWebSearch;
            _executionSelection = executionSelection;
            _assistantIdentity = agentOptions.Value.GetAssistantIdentity();
        }

        /// <inheritdoc />
        public async Task<AgentChatResponse> RunAsync(
            string message,
            IReadOnlyList<AgentChatImage> images,
            string? sessionId,
            CancellationToken ct = default)
        {
            await _executionSelection.LoadAsync(ct);
            var isNewSession = string.IsNullOrWhiteSpace(sessionId);

            var contents = new List<AIContent>();

            if (!string.IsNullOrWhiteSpace(message))
            {
                contents.Add(new TextContent(message));
            }
            else
            {
                contents.Add(new TextContent(
                    "Analyse the attached images and explain the relevant financial information clearly."));
            }

            foreach (var image in images)
            {
                contents.Add(new DataContent(image.Data, image.MediaType)
                {
                    Name = image.FileName
                });
            }

            var userMessage = new ChatMessage(ChatRole.User, contents);

            var agent = await _agentFactory.CreateAsync(userMessage, ct);
            var session = await agent.CreateSessionAsync(cancellationToken: ct);
            var userId = _currentUser.UserId;

            if (!isNewSession && await _historyProvider.RestoreSessionAsync(session, sessionId!, userId, ct))
            {
                _logger.LogDebug("Restored owned chat session.");
            }
            else
            {
                await _historyProvider.StartSessionAsync(session, userId, ct);
            }

            var ownedSessionId = _historyProvider.GetSessionId(session);
            _activity.RecordSession(ownedSessionId);
            _approvals.BeginTurn(ownedSessionId);
            var transcriptStarted = false;
            try
            {
                await _activity.ReportAsync(FinancialChatActivityStage.Working, ct);
                var directReply = FinancialChatIdentityReply.Create(message, images.Count > 0, _assistantIdentity) ??
                    await _publicWebSearch.SearchIfRequestedAsync(message, images.Count > 0, ct);
                if (directReply is not null)
                {
                    await _activity.ReportAsync(FinancialChatActivityStage.PreparingReply, ct);
                    transcriptStarted = true;
                    await _historyProvider.StoreTranscriptTurnAsync(session, message, images, directReply, ct);
                    return new AgentChatResponse(_historyProvider.GetSessionId(session), directReply, null, null);
                }

                var result = await agent.RunAsync<FinancialChatResponse>(
                    userMessage,
                    session,
                    ResponseSerializerOptions,
                    cancellationToken: ct);

                var resolvedSessionId = _historyProvider.GetSessionId(session);

                await _activity.ReportAsync(FinancialChatActivityStage.PreparingReply, ct);
                var proposal = _approvals.GetPending();
                var group = _approvals.SealPendingGroup();
                var normalizedResponse = proposal is null && group is null
                    ? Normalize(_toolOutcomes.Apply(result.Result), _approvals.GetCompletedRecords())
                    : new FinancialChatResponse
                    {
                        Summary = "Review the proposed change before Financial Chat can apply it.",
                        WriteDestinations = _approvals.GetCompletedRecords()
                    };
                transcriptStarted = true;
                await _historyProvider.StoreTranscriptTurnAsync(
                    session,
                    message,
                    images,
                    normalizedResponse,
                    ct);

                return new AgentChatResponse(
                    resolvedSessionId,
                    normalizedResponse,
                    proposal,
                    group);
            }
            catch
            {
                _approvals.AbandonTurn();
                var confirmed = _approvals.GetCompletedRecords();
                var unknown = _approvals.WriteOutcomeUnknown;
                using var recovery = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                try
                {
                    if (confirmed.Count > 0 || unknown)
                    {
                        await _historyProvider.RecordInterruptedWriteContextAsync(session, confirmed, unknown, recovery.Token);
                    }

                    if (ct.IsCancellationRequested && !transcriptStarted)
                    {
                        var summary = unknown
                            ? "Response interrupted. A write may have completed. Verify it before retrying."
                            : confirmed.Count > 0
                                ? "Response interrupted. Confirmed changes were kept."
                                : "Response interrupted.";
                        await _historyProvider.StoreTranscriptTurnAsync(session, message, images,
                            new FinancialChatResponse { Summary = summary, WriteDestinations = confirmed }, recovery.Token);
                    }
                }
                catch (Exception)
                {
                    unknown |= confirmed.Count > 0;
                    _logger.LogWarning("Financial Chat interruption recovery could not be persisted.");
                }

                _activity.RecordInterruptedWrites(confirmed, unknown);
                throw;
            }
        }

        private static JsonSerializerOptions CreateSerializerOptions()
        {
            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            options.Converters.Add(new JsonStringEnumConverter());
            return options;
        }

        private static FinancialChatResponse Normalize(FinancialChatResponse response,
            IReadOnlyList<FinancialChatRecordDestination> completedRecords)
        {
            var metrics = response.Metrics
                .Where(metric => !string.IsNullOrWhiteSpace(metric.Value) && !string.IsNullOrWhiteSpace(metric.Label))
                .Take(3)
                .Select(metric => new FinancialChatMetric
                {
                    Value = NormalizeText(metric.Value, 80),
                    Label = NormalizeText(metric.Label, 50),
                    Context = NormalizeText(metric.Context, 100),
                    Tone = metric.Tone
                })
                .ToArray();

            var highlights = response.Highlights
                .Where(highlight => !string.IsNullOrWhiteSpace(highlight.Title))
                .Take(3)
                .Select(highlight => new FinancialChatHighlight
                {
                    Title = NormalizeText(highlight.Title, 80),
                    Detail = NormalizeText(highlight.Detail, 220),
                    Tone = highlight.Tone
                })
                .ToArray();

            var details = response.Details
                .Where(detail => !string.IsNullOrWhiteSpace(detail))
                .Take(4)
                .Select(detail => NormalizeText(detail, 260))
                .ToArray();

            var relatedPage = response.RelatedPage is null
                ? null
                : new FinancialChatRelatedPage
                {
                    Label = GetRelatedPageLabel(response.RelatedPage.Page),
                    Page = response.RelatedPage.Page,
                    TransactionReferences = response.RelatedPage.TransactionReferences
                        .Where(reference =>
                            reference.TransactionId > 0 &&
                            !string.IsNullOrWhiteSpace(reference.Provider))
                        .DistinctBy(reference => $"{reference.Provider}:{reference.TransactionId}", StringComparer.OrdinalIgnoreCase)
                        .Take(100)
                        .Select(reference => new FinancialChatTransactionReference
                        {
                            Provider = NormalizeText(reference.Provider, 40),
                            TransactionId = reference.TransactionId,
                            Date = reference.Date.Date
                        })
                        .ToArray()
                };

            if (relatedPage?.Page == FinancialChatPage.Transactions &&
                relatedPage.TransactionReferences.Count == 0)
            {
                relatedPage = null;
            }

            var sources = response.Sources
                .Where(source =>
                    !string.IsNullOrWhiteSpace(source.Title) &&
                    IsPublicHttpUrl(source.Url))
                .DistinctBy(source => source.Url, StringComparer.OrdinalIgnoreCase)
                .Take(6)
                .Select(source => new FinancialChatSource
                {
                    Title = NormalizeText(source.Title, 120),
                    Publisher = NormalizeText(source.Publisher, 80),
                    Url = source.Url.Trim(),
                    PublishedDate = source.PublishedDate
                })
                .ToArray();

            return new FinancialChatResponse
            {
                Summary = NormalizeText(response.Summary, 360),
                Metrics = metrics,
                Table = NormalizeTable(response.Table),
                Highlights = highlights,
                Details = details,
                Sources = sources,
                RelatedPage = relatedPage,
                WriteDestinations = completedRecords
            };
        }

        private static bool IsPublicHttpUrl(string? value)
        {
            return Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        private static FinancialChatTable? NormalizeTable(FinancialChatTable? table)
        {
            if (table is null)
            {
                return null;
            }

            var columns = table.Columns
                .Where(column => !string.IsNullOrWhiteSpace(column))
                .Take(5)
                .Select(column => NormalizeText(column, 50))
                .ToArray();

            if (columns.Length < 2)
            {
                return null;
            }

            var rows = table.Rows
                .Where(row => row.Values.Count == columns.Length)
                .Take(8)
                .Select(row => new FinancialChatTableRow
                {
                    Values = row.Values
                        .Select(value => NormalizeText(value, 120))
                        .ToArray()
                })
                .ToArray();

            if (rows.Length == 0)
            {
                return null;
            }

            return new FinancialChatTable
            {
                Title = NormalizeText(table.Title, 80),
                Columns = columns,
                Rows = rows
            };
        }

        private static string NormalizeText(string? value, int maximumLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var normalized = string.Join(
                ' ',
                value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

            return normalized.Length <= maximumLength
                ? normalized
                : $"{normalized[..(maximumLength - 1)].TrimEnd()}…";
        }

        private static string GetRelatedPageLabel(FinancialChatPage page) => page switch
        {
            FinancialChatPage.Transactions => "View transactions",
            FinancialChatPage.Budgets => "Open budgets",
            FinancialChatPage.Savings => "Open savings",
            FinancialChatPage.Accounts => "View accounts",
            FinancialChatPage.Loans => "Open loans",
            FinancialChatPage.Reports => "Open reports",
            _ => "Open page"
        };
    }
}
