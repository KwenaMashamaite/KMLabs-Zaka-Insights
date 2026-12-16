using KMLabs.ZakaInsights.DTOs.Agent;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Web.Features.Chat.Models;
using KMLabs.ZakaInsights.Web.Features.Chat.Services;
using KMLabs.ZakaInsights.Web.Clients;
using Markdig;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using System.Security.Claims;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Web.Features.Chat.Pages
{
    public partial class Chat : IAsyncDisposable
    {
        private const string StorageKeyPrefix = "zakainsights.chat";

        private static readonly MarkdownPipeline MarkdownPipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .DisableHtml()
            .Build();

        [Inject] private IJSRuntime JS { get; set; } = default!;
        [Inject] private ChatConversationService Conversation { get; set; } = default!;
        [Inject] private AuthenticationStateProvider AuthenticationStateProvider { get; set; } = default!;
        [Inject] private IAgentClient AgentClient { get; set; } = default!;
        [Inject] private IZakaInsightsClient ChatSettingsClient { get; set; } = default!;

        private string _assistantName = FinancialChatIdentity.ProductName;
        private string? _draftMessage;
        private CancellationTokenSource? _openingRequest;
        private bool _isOpeningChat;
        private string? _chatOpeningError;
        private int _dictationEpoch;
        private bool _dictationBusy;
        private IReadOnlyList<ChatImageAttachment>? _dictationStartImages;
        private string? _attachmentErrorMessage;
        private ElementReference _messagesContainer;
        private IJSObjectReference? _chatModule;
        private readonly List<ChatImageAttachment> _selectedImages = [];
        private ChatImageAttachment? _previewImage;
        private int _fileInputKey;
        private bool _isDisposed;
        private string? _storageUserId;
        private bool _persistentHistoryEnabled;
        private bool _showDeleteRange;
        private bool _confirmDeleteRange;
        private bool _deleteRangeBusy;
        private bool _deleteRangeRefreshPending;
        private string? _deleteRangeError;
        private string? _deleteRangeResult;
        private DateTime _deleteRangeStart;
        private DateTime _deleteRangeEnd;
        private string _deleteRangeTimeZone = "UTC";
        private bool CanDeleteRange => _persistentHistoryEnabled && !_deleteRangeBusy &&
            !Conversation.IsResponding && !_dictationBusy && _loadingHistorySessionId is null;
        private bool _isLoadingHistory;
        private string? _loadingHistorySessionId;
        private string? _historyErrorMessage;
        private bool _isEditingTitle;
        private bool _isSavingTitle;
        private string? _titleDraft;
        private string? _titleErrorMessage;
        private IReadOnlyList<AgentChatSessionSummary> _historySessions = [];

        private string ActiveConversationTitle => _historySessions
            .FirstOrDefault(session => session.SessionId == Conversation.SessionId)?.Title
            ?? "New chat";

        protected override void OnInitialized()
        {
            Conversation.StateChanged += HandleConversationStateChanged;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            var chatModule = await GetChatModuleAsync();

            if (firstRender)
            {
                var identityTask = LoadAssistantIdentityAsync();
                var followUpTask = LoadFollowUpModeAsync();
                var userId = await GetAuthenticatedUserIdAsync();
                var handled = await ApplyChatOpeningPreferenceAsync(userId);
                if (!handled)
                {
                    if (!Conversation.IsOwnedBy(userId))
                    {
                        await RestoreFromStorageAsync(userId);
                    }
                    else
                    {
                        _storageUserId = userId;
                        await PersistToStorageAsync();
                    }
                }

                await LoadActivityPreferenceAsync(chatModule, userId);
                await LoadHistoryAsync();
                await identityTask;
                await followUpTask;

                StateHasChanged();
            }

            await chatModule.InvokeVoidAsync(
                "attachComposer",
                "chat-message-input",
                "chat-image-input");
        }

        private async Task LoadFollowUpModeAsync()
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try
            {
                var preference = await ChatSettingsClient.GetAsync<FinancialChatFollowUpSettings>("api/settings/ai/follow-up", deadline.Token);
                if (!_isDisposed)
                {
                    Conversation.FollowUpMode = preference.Mode == FinancialChatFollowUpSettings.Immediate
                        ? FinancialChatFollowUpSettings.Immediate : FinancialChatFollowUpSettings.Queue;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or JsonException)
            {
                Conversation.FollowUpMode = FinancialChatFollowUpSettings.Queue;
            }
        }

        private async Task LoadAssistantIdentityAsync()
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try
            {
                var identity = await AgentClient.GetIdentityAsync(deadline.Token);
                if (!_isDisposed && !string.IsNullOrWhiteSpace(identity.DisplayName))
                {
                    _assistantName = identity.DisplayName;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or JsonException)
            {
                // Keep the product name when an older backend or a transient failure prevents lookup.
            }
        }

        private async Task<bool> ApplyChatOpeningPreferenceAsync(string userId)
        {
            var version = _dictationEpoch;
            bool SafeToApply()
            {
                return !_isDisposed && version == _dictationEpoch && !Conversation.IsResponding && !_dictationBusy &&
                    Conversation.Pending.Count == 0 && !Conversation.NeedsReconciliation && !Conversation.IsOwnedBy(userId) &&
                    _loadingHistorySessionId is null && string.IsNullOrWhiteSpace(_draftMessage) &&
                    _selectedImages.Count == 0 && !Conversation.Messages.Any(message => message.ErrorMessage is not null);
            }

            if (!SafeToApply())
            {
                return true;
            }

            _openingRequest?.Cancel();
            var request = new CancellationTokenSource();
            _openingRequest = request;
            var ct = request.Token;
            var explicitMode = false;
            _chatOpeningError = null;
            try
            {
                var setting = await ChatSettingsClient.GetAsync<ChatOpeningSettings>("api/settings/ai/opening", ct);
                if (!SafeToApply() || ct.IsCancellationRequested)
                {
                    return true;
                }

                if (setting.Mode is not (ChatOpeningSettings.NewChat or ChatOpeningSettings.LastChat))
                {
                    return false;
                }

                explicitMode = true;
                _storageUserId = userId;
                if (setting.Mode == ChatOpeningSettings.NewChat || !setting.PersistentHistoryEnabled)
                {
                    Conversation.Replace([], null, userId);
                    await PersistToStorageAsync();
                    return true;
                }

                _isOpeningChat = true;
                StateHasChanged();
                var history = await AgentClient.GetHistoryAsync(ct);
                if (!SafeToApply() || ct.IsCancellationRequested)
                {
                    return true;
                }

                var newest = history.PersistentStorageEnabled ? history.Sessions.FirstOrDefault() : null;
                if (newest is null)
                {
                    Conversation.Replace([], null, userId);
                }
                else
                {
                    var session = await AgentClient.GetSessionAsync(newest.SessionId, ct);
                    if (!SafeToApply() || ct.IsCancellationRequested)
                    {
                        return true;
                    }

                    if (!string.Equals(session.SessionId, newest.SessionId, StringComparison.Ordinal))
                    {
                        Conversation.Replace([], null, userId);
                    }
                    else
                    {
                        Conversation.Replace(ConversationMessages(session), session.SessionId, userId);
                    }
                }

                await PersistToStorageAsync();
                return true;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return true;
            }
            catch (Exception)
            {
                if (!SafeToApply())
                {
                    return true;
                }

                if (explicitMode)
                {
                    Conversation.Replace([], null, userId);
                    _chatOpeningError = "The last chat couldn’t be reopened. You can start a new chat or retry.";
                    return true;
                }

                return false;
            }
            finally
            {
                if (ReferenceEquals(_openingRequest, request))
                {
                    _openingRequest = null;
                    _isOpeningChat = false;
                }

                request.Dispose();
            }
        }

        private async Task RetryChatOpeningAsync()
        {
            var userId = await GetAuthenticatedUserIdAsync();
            await ApplyChatOpeningPreferenceAsync(userId);
        }

        private static IEnumerable<ChatConversationMessage> ConversationMessages(AgentChatSession session)
        {
            return session.Messages.Select(message => new ChatConversationMessage(
                message.IsUser,
                message.Text,
                message.Response,
                message.Images.Select(image => new ChatImageAttachment(
                    image.FileName, image.MediaType, image.Data)).ToArray()));
        }

        private async Task LoadActivityPreferenceAsync(IJSObjectReference module, string userId)
        {
            try
            {
                var value = await module.InvokeAsync<string?>("loadFromStorage", GetStorageKey("showActivity", userId));
                Conversation.ShowAssistantActivity = value == "true";
            }
            catch (JSException)
            {
                Conversation.ShowAssistantActivity = false;
            }
        }

        private async Task ToggleAssistantActivityAsync(ChangeEventArgs args)
        {
            Conversation.ShowAssistantActivity = args.Value is true;
            try
            {
                var chatModule = await GetChatModuleAsync();
                var userId = _storageUserId ?? await GetAuthenticatedUserIdAsync();
                await chatModule.InvokeVoidAsync("saveToStorage", GetStorageKey("showActivity", userId),
                    Conversation.ShowAssistantActivity ? "true" : "false");
            }
            catch (JSException)
            {
                // The preference remains usable for the current circuit when storage is unavailable.
            }
        }

        private async Task RestoreFromStorageAsync(string userId)
        {
            _storageUserId = userId;

            try
            {
                var chatModule = await GetChatModuleAsync();
                var sessionId = await chatModule.InvokeAsync<string?>(
                    "loadFromStorage",
                    GetStorageKey("session", userId));

                var json = await chatModule.InvokeAsync<string?>(
                    "loadFromStorage",
                    GetStorageKey("messages", userId));

                if (!string.IsNullOrWhiteSpace(json))
                {
                    var stored = JsonSerializer.Deserialize<List<StoredMessage>>(json);
                    if (stored is { Count: > 0 })
                    {
                        var messages = stored.Select(message => new ChatConversationMessage(
                            message.IsUser,
                            message.Text,
                            message.Response,
                            (message.Images ?? [])
                                .Select(image => new ChatImageAttachment(image.FileName, image.MediaType, null))
                                .ToArray(),
                            errorMessage: message.IsPending
                                ? "This response was interrupted. Your message is still here and ready to retry."
                                : message.ErrorMessage));
                        Conversation.Initialize(messages, sessionId, userId);
                        return;
                    }
                }

                Conversation.Initialize([], sessionId, userId);
            }
            catch
            {
                Conversation.Initialize([], null, userId);
            }
        }

        private async Task PersistToStorageAsync()
        {
            try
            {
                _storageUserId ??= await GetAuthenticatedUserIdAsync();
                var stored = Conversation.Messages
                    .Select(message => new StoredMessage(
                        message.IsUser,
                        message.Text,
                        message.Response,
                        Images: message.Images
                            .Select(image => new StoredImage(image.FileName, image.MediaType))
                            .ToArray(),
                        message.IsPending,
                        message.ErrorMessage))
                    .ToList();
                var json = JsonSerializer.Serialize(stored);
                var chatModule = await GetChatModuleAsync();
                await chatModule.InvokeVoidAsync(
                    "saveToStorage",
                    GetStorageKey("messages", _storageUserId),
                    json);

                if (Conversation.SessionId is not null)
                {
                    await chatModule.InvokeVoidAsync(
                        "saveToStorage",
                        GetStorageKey("session", _storageUserId),
                        Conversation.SessionId);
                }
            }
            catch { }
        }

        private async Task SendMessageAsync()
        {
            var text = _draftMessage?.Trim();
            var images = _selectedImages.ToArray();

            if ((string.IsNullOrWhiteSpace(text) && images.Length == 0) || !Conversation.CanSubmit || _dictationBusy || _deleteRangeBusy || _showDeleteRange || _deleteRangeRefreshPending)
            {
                return;
            }

            _draftMessage = null;
            _selectedImages.Clear();
            _fileInputKey++;
            _attachmentErrorMessage = null;
            Conversation.Send(text ?? string.Empty, images);
            await PersistToStorageAsync();
            await ScrollToBottomAsync();
        }

        private void ResetDictation()
        {
            _dictationEpoch++;
            _dictationBusy = false;
            _dictationStartImages = null;
        }

        private void SetDictationBusy(int ownerEpoch, bool busy)
        {
            if (!_isDisposed && ownerEpoch == _dictationEpoch)
            {
                _dictationBusy = busy;
                if (busy)
                {
                    _dictationStartImages = _selectedImages.ToArray();
                }
            }
        }

        private async Task HandleDictationAsync(int ownerEpoch, VoiceInputTranscript transcript)
        {
            if (_isDisposed || ownerEpoch != _dictationEpoch || _dictationStartImages is not { } startImages ||
                string.IsNullOrWhiteSpace(transcript.Text))
            {
                return;
            }

            // Consume this capture once. Never auto-send text or attachments from another composer state.
            _dictationStartImages = null;
            var previous = _draftMessage ?? string.Empty;
            var emptyDraft = string.IsNullOrWhiteSpace(previous);
            var text = transcript.Text.Trim();
            _draftMessage = emptyDraft
                ? text
                : previous + (char.IsWhiteSpace(previous[^1]) ? string.Empty : " ") + text;

            if (transcript.AutoSend && emptyDraft && !_dictationBusy && !Conversation.IsResponding &&
                _loadingHistorySessionId is null && _selectedImages.SequenceEqual(startImages, ReferenceEqualityComparer.Instance))
            {
                await SendMessageAsync();
            }
        }

        private void CancelResponse()
        {
            Conversation.CancelResponse();
        }

        private async Task ShowDeleteRangeAsync()
        {
            if (!CanDeleteRange || _deleteRangeRefreshPending || _showDeleteRange)
            {
                return;
            }

            _deleteRangeBusy = true;
            _deleteRangeTimeZone = "UTC";
            var today = DateTime.UtcNow.Date;
            try
            {
                var module = await GetChatModuleAsync();
                var zone = await module.InvokeAsync<string>("getChatHistoryTimeZone");
                if (TimeZoneInfo.TryFindSystemTimeZoneById(zone, out var localZone))
                {
                    _deleteRangeTimeZone = zone;
                    today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, localZone).Date;
                }
            }
            catch (JSException)
            {
                // The confirmation explicitly states UTC when the browser zone is unavailable.
            }
            finally
            {
                _deleteRangeBusy = false;
            }

            if (!_isDisposed && CanDeleteRange)
            {
                _deleteRangeStart = _deleteRangeEnd = today;
                _deleteRangeError = _deleteRangeResult = null;
                _confirmDeleteRange = false;
                _showDeleteRange = true;
            }
        }

        private void ReviewDeleteRange()
        {
            if (_showDeleteRange && CanDeleteRange && _deleteRangeStart.Year >= 2 &&
                _deleteRangeEnd.Year <= 9998 && _deleteRangeStart <= _deleteRangeEnd)
            {
                _deleteRangeError = null;
                _confirmDeleteRange = true;
            }
        }

        private void DismissDeleteRange()
        {
            if (!_deleteRangeBusy)
            {
                _showDeleteRange = false;
                _confirmDeleteRange = false;
                _deleteRangeError = null;
            }
        }

        private async Task DeleteRangeAsync()
        {
            if (!_showDeleteRange || !_confirmDeleteRange || !CanDeleteRange || _deleteRangeError is not null)
            {
                return;
            }

            _deleteRangeBusy = true;
            try
            {
                var count = await AgentClient.DeleteSessionRangeAsync(new DeleteChatHistoryRangeRequest
                {
                    StartDate = DateOnly.FromDateTime(_deleteRangeStart),
                    EndDate = DateOnly.FromDateTime(_deleteRangeEnd),
                    TimeZoneId = _deleteRangeTimeZone,
                    Confirmed = true
                });

                _showDeleteRange = _confirmDeleteRange = false;
                _deleteRangeResult = count switch
                {
                    0 => "No saved chats matched these dates.",
                    1 => "Deleted 1 saved chat.",
                    _ => $"Deleted {count} saved chats."
                };
                if (count > 0)
                {
                    await ReconcileDeletedHistoryAsync();
                }
            }
            catch
            {
                _deleteRangeRefreshPending = true;
                _deleteRangeError = "Couldn’t confirm deletion. Close this dialog and refresh saved chats before trying again.";
            }
            finally
            {
                _deleteRangeBusy = false;
            }
        }

        private async Task ReconcileDeletedHistoryAsync()
        {
            _deleteRangeRefreshPending = true;
            try
            {
                var previousId = Conversation.SessionId;
                var wasSaved = previousId is not null && _historySessions.Any(row => row.SessionId == previousId);
                var result = await AgentClient.GetHistoryAsync();
                if (!result.PersistentStorageEnabled)
                {
                    return;
                }

                _historySessions = result.Sessions;
                if (wasSaved && Conversation.SessionId == previousId && !Conversation.IsResponding &&
                    !_historySessions.Any(row => row.SessionId == previousId))
                {
                    ResetDictation();
                    Conversation.Clear();
                    CancelTitleEdit();
                    await RemoveStoredConversationAsync();
                }

                _deleteRangeRefreshPending = false;
            }
            catch
            {
                // A failed refresh is reported separately from a confirmed deletion.
            }
        }

        private async Task RetryDeleteRangeRefreshAsync()
        {
            if (_deleteRangeRefreshPending && CanDeleteRange)
            {
                _deleteRangeBusy = true;
                try
                {
                    await ReconcileDeletedHistoryAsync();
                }
                finally
                {
                    _deleteRangeBusy = false;
                }
            }
        }

        private async Task ClearConversationAsync()
        {
            if (Conversation.Pending.Count > 0 || Conversation.NeedsReconciliation) return;
            ResetDictation();
            var sessionId = Conversation.SessionId;
            if (_persistentHistoryEnabled && sessionId is not null)
            {
                await AgentClient.DeleteSessionAsync(sessionId);
            }

            Conversation.Clear();
            _selectedImages.Clear();
            _fileInputKey++;
            _attachmentErrorMessage = null;
            CancelTitleEdit();

            try
            {
                var chatModule = await GetChatModuleAsync();
                _storageUserId ??= await GetAuthenticatedUserIdAsync();
                await chatModule.InvokeVoidAsync(
                    "removeFromStorage",
                    GetStorageKey("messages", _storageUserId));
                await chatModule.InvokeVoidAsync(
                    "removeFromStorage",
                    GetStorageKey("session", _storageUserId));
            }
            catch { }

            StateHasChanged();
            await LoadHistoryAsync();
        }

        private async Task StartNewConversationAsync()
        {
            if (Conversation.Pending.Count > 0 || Conversation.IsResponding) return;
            ResetDictation();
            Conversation.Clear();
            _selectedImages.Clear();
            _fileInputKey++;
            _attachmentErrorMessage = null;
            _historyErrorMessage = null;
            CancelTitleEdit();
            await RemoveStoredConversationAsync();
        }

        private async Task SelectHistorySessionAsync(string sessionId)
        {
            if (Conversation.IsResponding || Conversation.Pending.Count > 0 || Conversation.NeedsReconciliation || _loadingHistorySessionId is not null || _deleteRangeBusy || _showDeleteRange || _deleteRangeRefreshPending)
            {
                return;
            }

            try
            {
                ResetDictation();
                _loadingHistorySessionId = sessionId;
                _historyErrorMessage = null;
                CancelTitleEdit();
                StateHasChanged();

                var session = await AgentClient.GetSessionAsync(sessionId);
                _storageUserId ??= await GetAuthenticatedUserIdAsync();
                Conversation.Replace(ConversationMessages(session), session.SessionId, _storageUserId);
                await PersistToStorageAsync();
                await ScrollToBottomAsync();
            }
            catch
            {
                _historyErrorMessage = "This chat could not be opened. Please try again.";
            }
            finally
            {
                _loadingHistorySessionId = null;
                if (!_isDisposed)
                {
                    StateHasChanged();
                }
            }
        }

        private void BeginTitleEdit()
        {
            if (Conversation.SessionId is null || Conversation.IsResponding)
            {
                return;
            }

            _titleDraft = ActiveConversationTitle;
            _titleErrorMessage = null;
            _isEditingTitle = true;
        }

        private void CancelTitleEdit()
        {
            _isEditingTitle = false;
            _isSavingTitle = false;
            _titleDraft = null;
            _titleErrorMessage = null;
        }

        private async Task SaveTitleAsync()
        {
            var sessionId = Conversation.SessionId;
            var title = _titleDraft?.Trim();
            if (sessionId is null)
            {
                CancelTitleEdit();
                return;
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                _titleErrorMessage = "Enter a title for this chat.";
                return;
            }

            try
            {
                _isSavingTitle = true;
                _titleErrorMessage = null;
                await AgentClient.UpdateSessionTitleAsync(sessionId, title);
                _isEditingTitle = false;
                _titleDraft = null;
                await LoadHistoryAsync();
            }
            catch
            {
                _titleErrorMessage = "The chat title could not be changed. Please try again.";
            }
            finally
            {
                _isSavingTitle = false;
                if (!_isDisposed)
                {
                    StateHasChanged();
                }
            }
        }

        private async Task HandleTitleKeyDownAsync(KeyboardEventArgs args)
        {
            if (args.Key == "Enter")
            {
                await SaveTitleAsync();
            }
            else if (args.Key == "Escape")
            {
                CancelTitleEdit();
            }
        }

        private async Task LoadHistoryAsync()
        {
            try
            {
                _isLoadingHistory = _historySessions.Count == 0;
                if (!_isDisposed)
                {
                    StateHasChanged();
                }

                var history = await AgentClient.GetHistoryAsync();
                _persistentHistoryEnabled = history.PersistentStorageEnabled;
                _historySessions = history.Sessions;
            }
            catch
            {
                _persistentHistoryEnabled = false;
                _historySessions = [];
            }
            finally
            {
                _isLoadingHistory = false;
                if (!_isDisposed)
                {
                    StateHasChanged();
                }
            }
        }

        private async Task RemoveStoredConversationAsync()
        {
            try
            {
                var chatModule = await GetChatModuleAsync();
                _storageUserId ??= await GetAuthenticatedUserIdAsync();
                await chatModule.InvokeVoidAsync(
                    "removeFromStorage",
                    GetStorageKey("messages", _storageUserId));
                await chatModule.InvokeVoidAsync(
                    "removeFromStorage",
                    GetStorageKey("session", _storageUserId));
            }
            catch
            {
            }
        }

        private static string FormatHistoryDate(DateTime value)
        {
            var local = value.ToLocalTime();
            return local.Date == DateTime.Today
                ? local.ToString("HH:mm")
                : local.ToString("dd MMM");
        }

        private void RetryResponse(ChatConversationMessage failedMessage)
        {
            Conversation.Retry(failedMessage);
        }

        private async Task ScrollToBottomAsync()
        {
            try
            {
                var chatModule = await GetChatModuleAsync();
                await chatModule.InvokeVoidAsync("scrollToBottom", _messagesContainer);
            }
            catch { }
        }

        private void HandleConversationStateChanged()
        {
            if (_isDisposed)
            {
                return;
            }

            _ = InvokeAsync(async () =>
            {
                if (_isDisposed)
                {
                    return;
                }

                StateHasChanged();
                await PersistToStorageAsync();
                if (!Conversation.IsResponding &&
                    _persistentHistoryEnabled &&
                    Conversation.SessionId is not null)
                {
                    await LoadHistoryAsync();
                }
                await ScrollToBottomAsync();
            });
        }

        private async Task HandleImageSelectedAsync(InputFileChangeEventArgs args)
        {
            _attachmentErrorMessage = null;

            var remainingSlots = AgentChatRequest.MaximumImageCount - _selectedImages.Count;
            if (remainingSlots == 0)
            {
                _attachmentErrorMessage = $"You can attach up to {AgentChatRequest.MaximumImageCount} images per message.";
                return;
            }

            var files = args.GetMultipleFiles(args.FileCount);
            if (files.Count > remainingSlots)
            {
                _attachmentErrorMessage = $"Only the first {remainingSlots} image{(remainingSlots == 1 ? string.Empty : "s")} was attached. The limit is {AgentChatRequest.MaximumImageCount} per message.";
            }

            foreach (var file in files.Take(remainingSlots))
            {
                if (!AgentChatImage.IsSupportedMediaType(file.ContentType))
                {
                    _attachmentErrorMessage = "Attach PNG, JPEG, WebP, or GIF images only.";
                    continue;
                }

                if (file.Size > AgentChatImage.MaximumSizeInBytes)
                {
                    _attachmentErrorMessage = "Each image must be 4 MB or smaller.";
                    continue;
                }

                try
                {
                    await using var stream = file.OpenReadStream(AgentChatImage.MaximumSizeInBytes);
                    using var buffer = new MemoryStream();
                    await stream.CopyToAsync(buffer);

                    var fileName = Path.GetFileName(file.Name);
                    if (fileName.Length > 255)
                    {
                        fileName = fileName[..255];
                    }

                    _selectedImages.Add(new ChatImageAttachment(fileName, file.ContentType, buffer.ToArray()));
                }
                catch (IOException)
                {
                    _attachmentErrorMessage = $"ZakaInsights could not read {file.Name}. Choose another image.";
                }
            }

            _fileInputKey++;
        }

        private void RemoveSelectedImage(ChatImageAttachment image)
        {
            if (ReferenceEquals(_previewImage, image))
            {
                _previewImage = null;
            }

            _selectedImages.Remove(image);
            _fileInputKey++;
            _attachmentErrorMessage = null;
        }

        private void OpenImagePreview(ChatImageAttachment image)
        {
            if (image.DataUrl is not null)
            {
                _previewImage = image;
            }
        }

        private void CloseImagePreview()
        {
            _previewImage = null;
        }

        private static string FormatFileSize(int bytes)
        {
            return bytes < 1024 * 1024
                ? $"{Math.Max(1, bytes / 1024d):0.#} KB"
                : $"{bytes / 1024d / 1024d:0.#} MB";
        }

        private async Task<IJSObjectReference> GetChatModuleAsync()
        {
            _chatModule ??= await JS.InvokeAsync<IJSObjectReference>("import", "./chat.js");
            return _chatModule;
        }

        private async Task<string> GetAuthenticatedUserIdAsync()
        {
            var authenticationState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
            return authenticationState.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new UnauthorizedAccessException("A signed-in user is required to load chat history.");
        }

        private static string GetStorageKey(string value, string userId)
        {
            return $"{StorageKeyPrefix}.{value}.{userId}";
        }

        /// <summary>Converts markdown text to sanitised HTML for rendering.</summary>
        internal static string ToHtml(string markdown) =>
            Markdown.ToHtml(markdown, MarkdownPipeline);

        public async ValueTask DisposeAsync()
        {
            _isDisposed = true;
            _openingRequest?.Cancel();
            Conversation.StateChanged -= HandleConversationStateChanged;

            if (_chatModule is not null)
            {
                try
                {
                    await _chatModule.DisposeAsync();
                }
                catch (JSDisconnectedException)
                {
                    // The browser circuit has already disconnected.
                }
            }
        }

        private sealed record StoredMessage(
            bool IsUser,
            string Text,
            FinancialChatResponse? Response = null,
            IReadOnlyList<StoredImage>? Images = null,
            bool IsPending = false,
            string? ErrorMessage = null);

        private sealed record StoredImage(string FileName, string MediaType);
    }
}
