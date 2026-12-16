using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.DTOs.Agent;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Features.Chat.Models;

namespace KMLabs.ZakaInsights.Web.Features.Chat.Services
{
    /// <summary>
    /// Owns chat conversation state and in-flight generation independently of the chat page lifecycle.
    /// </summary>
    internal sealed class ChatConversationService : IDisposable
    {
        private readonly IAgentClient _agentClient;
        private readonly List<ChatConversationMessage> _messages = [];
        private CancellationTokenSource? _responseCts;
        private string? _sessionId;
        private string? _ownerUserId;
        private int _operationVersion;
        private readonly List<ChatConversationMessage> _pending = [];
        private Guid? _turnId;
        private ChatConversationMessage? _activeReply;
        private bool _reconciling;
        private bool _unsettled;
        private bool _pauseQueue;
        private int _conversationVersion;
        private string? _activityText;

        /// <summary>
        /// Creates scoped chat conversation state.
        /// </summary>
        /// <param name="agentClient">The client used to generate financial responses.</param>
        public ChatConversationService(IAgentClient agentClient)
        {
            _agentClient = agentClient;
        }

        /// <summary>
        /// Raised whenever messages or response state changes.
        /// </summary>
        public event Action? StateChanged;

        /// <summary>
        /// Gets the current conversation entries.
        /// </summary>
        public IReadOnlyList<ChatConversationMessage> Messages => _messages;

        /// <summary>
        /// Gets whether a response is currently being generated.
        /// </summary>
        public bool IsResponding { get; private set; }

        /// <summary>Gets the customer’s pending follow-ups, in send order.</summary>
        public IReadOnlyList<ChatConversationMessage> Pending => _pending;

        /// <summary>Gets or sets the customer’s current follow-up preference.</summary>
        public string FollowUpMode { get; set; } = FinancialChatFollowUpSettings.Queue;

        /// <summary>Indicates whether a new message can be accepted.</summary>
        public bool CanSubmit => !_unsettled && !IsDecidingApproval && _pending.Count < 5;

        /// <summary>Indicates whether the prior response must be checked before another message can be sent.</summary>
        public bool NeedsReconciliation => _unsettled;

        /// <summary>Indicates whether the queue is paused after a stop or uncertain outcome.</summary>
        public bool IsQueuePaused => _pauseQueue;

        /// <summary>Gets or sets whether this browser should display assistant activity.</summary>
        public bool ShowAssistantActivity { get; set; }

        /// <summary>Gets visible progress for the active operation only.</summary>
        public string? ActivityText => IsResponding && ShowAssistantActivity ? _activityText : null;

        /// <summary>
        /// Gets whether stored conversation state has been loaded for this browser circuit.
        /// </summary>
        public bool IsInitialized { get; private set; }

        /// <summary>
        /// Gets the opaque agent session identifier used for conversation continuity.
        /// </summary>
        public string? SessionId => _sessionId;

        public AgentWriteApproval? Approval { get; private set; }

        public AgentWriteApprovalGroup? ApprovalGroup { get; private set; }

        public IReadOnlyList<string> GroupApprovalResults { get; private set; } = [];

        public bool IsDecidingApproval { get; private set; }

        public string? ApprovalStatus { get; private set; }

        /// <summary>
        /// Determines whether the loaded conversation belongs to the supplied authenticated user.
        /// </summary>
        /// <param name="userId">The authenticated user's account identifier.</param>
        /// <returns><see langword="true"/> when the active conversation belongs to the user.</returns>
        public bool IsOwnedBy(string userId)
        {
            return IsInitialized &&
                   string.Equals(_ownerUserId, userId, StringComparison.Ordinal);
        }

        /// <summary>
        /// Initializes the scoped conversation from browser storage once.
        /// </summary>
        /// <param name="messages">Previously stored messages.</param>
        /// <param name="sessionId">The previously stored agent session identifier.</param>
        /// <param name="userId">The authenticated owner of the stored conversation.</param>
        public void Initialize(
            IEnumerable<ChatConversationMessage> messages,
            string? sessionId,
            string userId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            if (IsOwnedBy(userId))
            {
                return;
            }

            _operationVersion++;
            _conversationVersion++;
            _pending.Clear();
            _pauseQueue = false;
            _reconciling = false;
            _unsettled = false;
            _turnId = null;
            _activeReply = null;
            _responseCts?.Cancel();
            _responseCts?.Dispose();
            _responseCts = null;
            _messages.Clear();
            _messages.AddRange(messages);
            _sessionId = sessionId;
            Approval = null;
            ApprovalGroup = null;
            GroupApprovalResults = [];
            ApprovalStatus = null;
            _ownerUserId = userId;
            IsResponding = false;
            IsInitialized = true;
            NotifyStateChanged();
        }

        /// <summary>
        /// Replaces the active conversation with a retained conversation selected by the user.
        /// </summary>
        /// <param name="messages">The ordered customer-visible messages to display.</param>
        /// <param name="sessionId">The retained conversation identifier used for follow-up requests.</param>
        /// <param name="userId">The authenticated owner of the retained conversation.</param>
        /// <remarks>
        /// Any in-flight response is cancelled before the selected conversation becomes active.
        /// </remarks>
        public void Replace(
            IEnumerable<ChatConversationMessage> messages,
            string? sessionId,
            string userId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
            _operationVersion++;
            _conversationVersion++;
            _pending.Clear();
            _pauseQueue = false;
            _reconciling = false;
            _unsettled = false;
            _turnId = null;
            _activeReply = null;
            _responseCts?.Cancel();
            _responseCts?.Dispose();
            _responseCts = null;
            _messages.Clear();
            _messages.AddRange(messages);
            _sessionId = sessionId;
            Approval = null;
            ApprovalGroup = null;
            GroupApprovalResults = [];
            ApprovalStatus = null;
            _ownerUserId = userId;
            IsResponding = false;
            IsInitialized = true;
            NotifyStateChanged();
        }

        /// <summary>
        /// Starts generating a response while retaining ownership beyond the current page instance.
        /// </summary>
        /// <param name="text">The submitted prompt.</param>
        /// <param name="images">Images submitted with the prompt.</param>
        public void Send(string text, IReadOnlyList<ChatImageAttachment> images)
        {
            if (!CanSubmit || (string.IsNullOrWhiteSpace(text) && images.Count == 0))
            {
                return;
            }

            var userMessage = new ChatConversationMessage(true, text, images: images.ToArray());
            if (IsResponding || _reconciling || _pending.Count > 0 || Approval is not null || ApprovalGroup is not null)
            {
                _pending.Add(userMessage);
                NotifyStateChanged();
                if (IsResponding && !_pauseQueue && FollowUpMode == FinancialChatFollowUpSettings.Immediate)
                {
                    _ = InterruptAsync(resume: true);
                }
                else
                {
                    DrainPending();
                }

                return;
            }

            _pauseQueue = false;
            ApprovalStatus = null;
            GroupApprovalResults = [];
            _messages.Add(userMessage);
            StartResponse(userMessage);
        }

        /// <summary>Removes a follow-up which has not started.</summary>
        public void RemovePending(ChatConversationMessage message)
        {
            if (_pending.Remove(message)) NotifyStateChanged();
        }

        /// <summary>Resumes dispatch of pending follow-ups after a confirmed stop.</summary>
        public void ResumePending()
        {
            if (_unsettled) return;
            _pauseQueue = false;
            DrainPending();
        }

        private void DrainPending()
        {
            if (_pending.Count == 0 || _pauseQueue || _unsettled || _reconciling || IsResponding || IsDecidingApproval ||
                Approval is not null || ApprovalGroup is not null) return;

            var next = _pending[0];
            _pending.RemoveAt(0);
            _messages.Add(next);
            StartResponse(next);
        }

        /// <summary>
        /// Retries the failed response without duplicating the original customer prompt.
        /// </summary>
        /// <param name="failedMessage">The failed assistant entry displayed with the retry action.</param>
        public void Retry(ChatConversationMessage failedMessage)
        {
            if (IsResponding || _reconciling || _unsettled || failedMessage.WriteRetryBlocked)
            {
                return;
            }

            var failedIndex = _messages.IndexOf(failedMessage);
            if (failedIndex <= 0 || _messages[failedIndex - 1].IsUser is false)
            {
                return;
            }

            var userMessage = _messages[failedIndex - 1];
            _messages.RemoveAt(failedIndex);
            StartResponse(userMessage);
        }

        /// <summary>
        /// Requests cancellation of the current response. The prompt remains available for retry.
        /// </summary>
        public async Task DecideApprovalAsync(bool approve)
        {
            var approval = Approval;
            if (approval is null || IsDecidingApproval || IsResponding || approval.SessionId != _sessionId)
            {
                return;
            }

            IsDecidingApproval = true;
            NotifyStateChanged();
            try
            {
                var result = await _agentClient.DecideWriteAsync(approval.Id, new DecideAgentWriteApprovalRequest
                {
                    SessionId = approval.SessionId,
                    Approve = approve
                });
                if (Approval?.Id == approval.Id)
                {
                    if (result.Status == "applied" && result.Destination is { IsValid: true } destination)
                    {
                        _messages.Add(new ChatConversationMessage(false, string.Empty,
                            new FinancialChatResponse { Summary = "Change applied.", WriteDestinations = [destination] }));
                    }

                    ApprovalStatus = result.Status switch
                    {
                        "applied" => "Change applied.",
                        "rejected" => "Change rejected.",
                        _ => "This proposal is no longer available. Ask again for a new proposal."
                    };
                }
            }
            catch
            {
                if (Approval?.Id == approval.Id)
                {
                    ApprovalStatus = "Couldn’t confirm the outcome. Check the record before trying again.";
                }
            }
            finally
            {
                if (Approval?.Id == approval.Id)
                {
                    Approval = null;
                }
                IsDecidingApproval = false;
                if (ApprovalStatus?.Contains("couldn", StringComparison.OrdinalIgnoreCase) == true ||
                    GroupApprovalResults.Any(result => result.Contains("unknown", StringComparison.OrdinalIgnoreCase))) _pauseQueue = true;
                NotifyStateChanged();
                DrainPending();
            }
        }

        public async Task DecideApprovalGroupAsync(bool approve)
        {
            var group = ApprovalGroup;
            if (group is null || IsDecidingApproval || IsResponding || group.SessionId != _sessionId)
            {
                return;
            }

            IsDecidingApproval = true;
            NotifyStateChanged();
            try
            {
                var result = await _agentClient.DecideWriteGroupAsync(group.Id, new DecideAgentWriteGroupRequest
                {
                    SessionId = group.SessionId,
                    ItemIds = group.Items.Select(item => item.Id).ToArray(),
                    Approve = approve
                });
                if (ApprovalGroup?.Id == group.Id)
                {
                    ApprovalStatus = result.Decision switch
                    {
                        "accepted" => "Group approved. Check each operation’s result below.",
                        "rejected" => "Group rejected. No changes were applied.",
                        _ => "This group is no longer available."
                    };
                    var destinations = result.Items.Where(item => item.Status == "applied")
                        .Select(item => item.Destination).OfType<FinancialChatRecordDestination>()
                        .Where(destination => destination.IsValid).Distinct().ToArray();
                    if (destinations.Length > 0)
                    {
                        _messages.Add(new ChatConversationMessage(false, string.Empty,
                            new FinancialChatResponse { Summary = "Confirmed changes.", WriteDestinations = destinations }));
                    }

                    GroupApprovalResults = result.Items.Select(item =>
                    {
                        var original = group.Items.FirstOrDefault(proposal => proposal.Id == item.Id);
                        var status = item.Status switch
                        {
                            "applied" => "Applied",
                            "rejected" => "Rejected",
                            "unavailable" => "Not applied",
                            _ => "Outcome unknown; check the record"
                        };
                        return $"{original?.Operation ?? "Operation"} ({original?.Target ?? "record"}): {status}";
                    }).ToArray();
                }
            }
            catch
            {
                if (ApprovalGroup?.Id == group.Id)
                {
                    ApprovalStatus = "Couldn’t confirm the group outcome. Check the records before trying again.";
                }
            }
            finally
            {
                if (ApprovalGroup?.Id == group.Id)
                {
                    ApprovalGroup = null;
                }
                IsDecidingApproval = false;
                if (ApprovalStatus?.Contains("confirm", StringComparison.OrdinalIgnoreCase) == true) _pauseQueue = true;
                NotifyStateChanged();
                DrainPending();
            }
        }

        public void CancelResponse()
        {
            _pauseQueue = true;
            _ = InterruptAsync(resume: false);
        }

        /// <summary>Checks a prior response before retrying or continuing the queue.</summary>
        public Task ReconcileAsync() => InterruptAsync(resume: false);

        private async Task InterruptAsync(bool resume)
        {
            if (_reconciling || _turnId is not { } turnId || _activeReply is not { } message ||
                (!IsResponding && !_unsettled)) return;

            var conversation = _conversationVersion;
            _reconciling = true;
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
                var status = new FinancialChatTurnStatus("unknown");
                for (var attempts = 0; attempts < 3; attempts++)
                {
                    status = await _agentClient.InterruptTurnAsync(turnId, timeout.Token);
                    if (status.State != "unknown") break;
                    await Task.Delay(TimeSpan.FromMilliseconds(100 * (attempts + 1)), timeout.Token);
                }

                if (conversation != _conversationVersion) return;
                if (status.State is "unknown" or "running")
                {
                    if (message.IsPending || message.ErrorMessage is not null) MarkUnsettled();
                    return;
                }

                _operationVersion++;
                _responseCts?.Cancel();
                _responseCts?.Dispose();
                _responseCts = null;
                IsResponding = false;
                _unsettled = false;
                _sessionId = status.SessionId ?? status.Reply?.SessionId ?? _sessionId;
                if (status is { State: "completed", Reply: { } reply })
                {
                    CompleteResponse(message, reply);
                    return;
                }

                Approval = null;
                ApprovalGroup = null;
                _pauseQueue |= status.WriteOutcomeUnknown;
                message.WriteRetryBlocked = status.WriteOutcomeUnknown || status.ConfirmedWrites is { Count: > 0 };
                var acknowledgement = status.WriteOutcomeUnknown
                    ? "A write may have completed. Check its outcome before continuing."
                    : status.ConfirmedWrites is { Count: > 0 }
                        ? "Confirmed changes were kept. Interrupting did not undo them."
                        : null;
                if (status.ConfirmedWrites is { Count: > 0 })
                {
                    message.Complete(new FinancialChatResponse { Summary = acknowledgement!, WriteDestinations = status.ConfirmedWrites });
                }
                else
                {
                    message.Fail(acknowledgement ?? (resume ? "Interrupted by your follow-up." : "Stopped. Your message remains here."));
                }
            }
            catch (Exception)
            {
                if (conversation == _conversationVersion && (message.IsPending || message.ErrorMessage is not null)) MarkUnsettled();
            }
            finally
            {
                if (conversation == _conversationVersion)
                {
                    _reconciling = false;
                    NotifyStateChanged();
                    DrainPending();
                }
            }
        }

        private void MarkUnsettled()
        {
            _pauseQueue = true;
            _unsettled = true;
            ApprovalStatus = "Could not confirm the last response or its writes. Check its status before sending again.";
        }

        /// <summary>
        /// Clears the active conversation and cancels generation without restoring an interrupted entry.
        /// </summary>
        public void Clear()
        {
            _operationVersion++;
            _conversationVersion++;
            _pending.Clear();
            _pauseQueue = false;
            _reconciling = false;
            _unsettled = false;
            _turnId = null;
            _activeReply = null;
            _responseCts?.Cancel();
            _responseCts?.Dispose();
            _responseCts = null;
            _messages.Clear();
            _sessionId = null;
            Approval = null;
            ApprovalGroup = null;
            GroupApprovalResults = [];
            ApprovalStatus = null;
            IsResponding = false;
            IsInitialized = true;
            NotifyStateChanged();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _operationVersion++;
            _conversationVersion++;
            _pending.Clear();
            _pauseQueue = false;
            _reconciling = false;
            _unsettled = false;
            _turnId = null;
            _activeReply = null;
            _responseCts?.Cancel();
            _responseCts?.Dispose();
        }

        private void StartResponse(ChatConversationMessage userMessage)
        {
            var assistantMessage = new ChatConversationMessage(
                false,
                string.Empty,
                isPending: true);
            _messages.Add(assistantMessage);

            _responseCts?.Dispose();
            _responseCts = new CancellationTokenSource();
            _activityText = null;
            IsResponding = true;
            var operationVersion = ++_operationVersion;
            var turnId = Guid.NewGuid();
            _turnId = turnId;
            _activeReply = assistantMessage;
            NotifyStateChanged();

            _ = GenerateResponseAsync(
                userMessage,
                assistantMessage,
                operationVersion,
                turnId,
                _responseCts.Token);
        }

        private async Task GenerateResponseAsync(
            ChatConversationMessage userMessage,
            ChatConversationMessage assistantMessage,
            int operationVersion,
            Guid turnId,
            CancellationToken cancellationToken)
        {
            try
            {
                var images = userMessage.Images
                    .Select(image => image.ToRequest())
                    .OfType<AgentChatImage>()
                    .ToArray();
                var result = ShowAssistantActivity
                    ? await _agentClient.SendWithActivityAsync(
                        userMessage.Text,
                        images,
                        _sessionId,
                        stage => ReportActivity(stage, operationVersion, cancellationToken),
                        cancellationToken, turnId)
                    : await _agentClient.SendAsync(userMessage.Text, images, _sessionId, cancellationToken, turnId);

                if (operationVersion != _operationVersion)
                {
                    return;
                }

                _unsettled = false;
                CompleteResponse(assistantMessage, result);
            }
            catch (OperationCanceledException)
            {
                if (operationVersion == _operationVersion)
                {
                    if (!_reconciling) MarkUnsettled();
                    assistantMessage.Fail("The response was stopped. Your message is still here.");
                }
            }
            catch (Exception ex)
            {
                if (operationVersion == _operationVersion)
                {
                    if (!_reconciling) MarkUnsettled();
                    assistantMessage.Fail(GetCustomerErrorMessage(ex));
                }
            }
            finally
            {
                if (operationVersion == _operationVersion)
                {
                    IsResponding = false;
                    _responseCts?.Dispose();
                    _responseCts = null;
                    NotifyStateChanged();
                    DrainPending();
                }
            }
        }

        private void CompleteResponse(ChatConversationMessage message, AgentChatResponse result)
        {
            _sessionId = result.SessionId;
            Approval = result.Approval?.SessionId == _sessionId ? result.Approval : null;
            ApprovalGroup = result.ApprovalGroup?.SessionId == _sessionId ? result.ApprovalGroup : null;
            GroupApprovalResults = [];
            ApprovalStatus = null;
            message.Complete(result.Response);
        }

        private void ReportActivity(string stage, int operationVersion, CancellationToken cancellationToken)
        {
            if (operationVersion != _operationVersion || cancellationToken.IsCancellationRequested)
            {
                return;
            }

            var text = stage switch
            {
                "working" => "Reading your question…",
                "checkingBudgets" => "Checking budget data…",
                "checkingSavings" => "Checking savings data…",
                "checkingTransactions" => "Checking transactions…",
                "checkingFinancialData" => "Checking financial records…",
                "preparingReply" => "Preparing your answer…",
                _ => null
            };

            if (text is not null && !string.Equals(_activityText, text, StringComparison.Ordinal))
            {
                _activityText = text;
                NotifyStateChanged();
            }
        }

        private static string GetCustomerErrorMessage(Exception exception)
        {
            return exception is FinancialChatClientException
                ? exception.Message
                : "ZakaInsights could not complete this response. Please try again.";
        }

        private void NotifyStateChanged()
        {
            StateChanged?.Invoke();
        }
    }
}
