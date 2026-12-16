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
            if (IsDecidingApproval)
            {
                return;
            }
            Approval = null;
            ApprovalGroup = null;
            GroupApprovalResults = [];
            ApprovalStatus = null;
            if (IsResponding || (string.IsNullOrWhiteSpace(text) && images.Count == 0))
            {
                return;
            }

            var userMessage = new ChatConversationMessage(true, text, images: images);
            _messages.Add(userMessage);
            StartResponse(userMessage);
        }

        /// <summary>
        /// Retries the failed response without duplicating the original customer prompt.
        /// </summary>
        /// <param name="failedMessage">The failed assistant entry displayed with the retry action.</param>
        public void Retry(ChatConversationMessage failedMessage)
        {
            if (IsResponding)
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
                NotifyStateChanged();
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
                NotifyStateChanged();
            }
        }

        public void CancelResponse()
        {
            _responseCts?.Cancel();
        }

        /// <summary>
        /// Clears the active conversation and cancels generation without restoring an interrupted entry.
        /// </summary>
        public void Clear()
        {
            _operationVersion++;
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
            NotifyStateChanged();

            _ = GenerateResponseAsync(
                userMessage,
                assistantMessage,
                operationVersion,
                _responseCts.Token);
        }

        private async Task GenerateResponseAsync(
            ChatConversationMessage userMessage,
            ChatConversationMessage assistantMessage,
            int operationVersion,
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
                        cancellationToken)
                    : await _agentClient.SendAsync(userMessage.Text, images, _sessionId, cancellationToken);

                if (operationVersion != _operationVersion)
                {
                    return;
                }

                _sessionId = result.SessionId;
                Approval = result.Approval?.SessionId == _sessionId ? result.Approval : null;
                ApprovalGroup = result.ApprovalGroup?.SessionId == _sessionId ? result.ApprovalGroup : null;
                GroupApprovalResults = [];
                ApprovalStatus = null;
                assistantMessage.Complete(result.Response);
            }
            catch (OperationCanceledException)
            {
                if (operationVersion == _operationVersion)
                {
                    assistantMessage.Fail("The response was stopped. Your message is still here and ready to retry.");
                }
            }
            catch (Exception ex)
            {
                if (operationVersion == _operationVersion)
                {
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
                }
            }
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
            return string.IsNullOrWhiteSpace(exception.Message)
                ? "ZakaInsights could not complete this response. Please try again."
                : exception.Message;
        }

        private void NotifyStateChanged()
        {
            StateChanged?.Invoke();
        }
    }
}
