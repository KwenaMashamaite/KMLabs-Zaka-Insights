using KMLabs.ZakaInsights.DTOs.Agent;
using KMLabs.ZakaInsights.Web.Features.Chat.Models;
using KMLabs.ZakaInsights.Web.Features.Chat.Services;
using Markdig;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Authorization;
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

        private string? _draftMessage;
        private string? _attachmentErrorMessage;
        private ElementReference _messagesContainer;
        private IJSObjectReference? _chatModule;
        private readonly List<ChatImageAttachment> _selectedImages = [];
        private ChatImageAttachment? _previewImage;
        private int _fileInputKey;
        private bool _isDisposed;
        private string? _storageUserId;

        protected override void OnInitialized()
        {
            Conversation.StateChanged += HandleConversationStateChanged;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            var chatModule = await GetChatModuleAsync();

            if (firstRender)
            {
                var userId = await GetAuthenticatedUserIdAsync();
                if (!Conversation.IsOwnedBy(userId))
                {
                    await RestoreFromStorageAsync(userId);
                }
                else
                {
                    _storageUserId = userId;
                    await PersistToStorageAsync();
                }

                StateHasChanged();
            }

            await chatModule.InvokeVoidAsync(
                "attachComposer",
                "chat-message-input",
                "chat-image-input");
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

            if ((string.IsNullOrWhiteSpace(text) && images.Length == 0) || Conversation.IsResponding)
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

        private void CancelResponse()
        {
            Conversation.CancelResponse();
        }

        private async Task ClearConversationAsync()
        {
            Conversation.Clear();
            _selectedImages.Clear();
            _fileInputKey++;
            _attachmentErrorMessage = null;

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
