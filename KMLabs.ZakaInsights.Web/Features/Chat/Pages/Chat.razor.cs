using KMLabs.ZakaInsights.DTOs.Agent;
using KMLabs.ZakaInsights.Web.Clients;
using Markdig;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Web.Features.Chat.Pages
{
    public partial class Chat : IAsyncDisposable
    {
        private const string StorageKeyMessages = "chat_messages";
        private const string StorageKeySessionId = "chat_session_id";

        private static readonly MarkdownPipeline MarkdownPipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .DisableHtml()
            .Build();

        [Inject] private IAgentClient AgentClient { get; set; } = default!;
        [Inject] private IJSRuntime JS { get; set; } = default!;

        private readonly List<ChatMessage> _messages = [];
        private string? _draftMessage;
        private string? _sessionId;
        private bool _isResponding;
        private string? _errorMessage;
        private ElementReference _messagesContainer;
        private CancellationTokenSource? _responseCts;
        private IJSObjectReference? _chatModule;
        private readonly List<ChatImage> _selectedImages = [];
        private ChatImage? _previewImage;
        private int _fileInputKey;

        protected override void OnInitialized()
        {
            // Messages are loaded after first render when JS is available
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            var chatModule = await GetChatModuleAsync();

            if (firstRender)
            {
                await RestoreFromStorageAsync();
                StateHasChanged();
            }

            await chatModule.InvokeVoidAsync(
                "attachComposer",
                "chat-message-input",
                "chat-image-input");
        }

        private async Task RestoreFromStorageAsync()
        {
            try
            {
                var chatModule = await GetChatModuleAsync();
                _sessionId = await chatModule.InvokeAsync<string?>("loadFromStorage", StorageKeySessionId);

                var json = await chatModule.InvokeAsync<string?>("loadFromStorage", StorageKeyMessages);

                if (!string.IsNullOrWhiteSpace(json))
                {
                    var stored = JsonSerializer.Deserialize<List<StoredMessage>>(json);
                    if (stored is { Count: > 0 })
                    {
                        _messages.Clear();
                        foreach (var m in stored)
                        {
                            _messages.Add(new ChatMessage(
                                m.IsUser ? Role.User : Role.Assistant,
                                m.Text,
                                m.Response,
                                images: (m.Images ?? [])
                                    .Select(image => new ChatImage(image.FileName, image.MediaType, null))
                                    .ToArray()));
                        }
                        return;
                    }
                }
            }
            catch
            {
                // Storage unavailable — keep the conversation empty
            }
        }

        private async Task PersistToStorageAsync()
        {
            try
            {
                var stored = _messages
                    .Select(message => new StoredMessage(
                        message.IsUser,
                        message.Text,
                        message.Response,
                        Images: message.Images
                            .Select(image => new StoredImage(image.FileName, image.MediaType))
                            .ToArray()))
                    .ToList();
                var json = JsonSerializer.Serialize(stored);
                var chatModule = await GetChatModuleAsync();
                await chatModule.InvokeVoidAsync("saveToStorage", StorageKeyMessages, json);

                if (_sessionId is not null)
                {
                    await chatModule.InvokeVoidAsync("saveToStorage", StorageKeySessionId, _sessionId);
                }
            }
            catch { }
        }

        private async Task SendMessageAsync()
        {
            var text = _draftMessage?.Trim();
            var images = _selectedImages.ToArray();

            if ((string.IsNullOrWhiteSpace(text) && images.Length == 0) || _isResponding)
            {
                return;
            }

            _draftMessage = null;
            _selectedImages.Clear();
            _fileInputKey++;
            _errorMessage = null;
            _messages.Add(new ChatMessage(Role.User, text ?? string.Empty, images: images));

            var assistantMessage = new ChatMessage(Role.Assistant, string.Empty);
            _messages.Add(assistantMessage);

            _responseCts = new CancellationTokenSource();
            _isResponding = true;
            StateHasChanged();
            await ScrollToBottomAsync();

            try
            {
                var result = await AgentClient.SendAsync(
                    text ?? string.Empty,
                    images
                        .Select(image => image.ToRequest())
                        .OfType<AgentChatImage>()
                        .ToArray(),
                    _sessionId,
                    _responseCts.Token);
                _sessionId = result.SessionId;
                assistantMessage.SetResponse(result.Response);

                await PersistToStorageAsync();
            }
            catch (OperationCanceledException)
            {
                _messages.Remove(assistantMessage);
                await PersistToStorageAsync();
            }
            catch (Exception ex)
            {
                _errorMessage = ex.Message;
                _messages.Remove(assistantMessage);
            }
            finally
            {
                _isResponding = false;
                _responseCts?.Dispose();
                _responseCts = null;
                StateHasChanged();
                await ScrollToBottomAsync();
            }
        }

        private void CancelResponse()
        {
            _responseCts?.Cancel();
        }

        private async Task ClearConversationAsync()
        {
            _responseCts?.Cancel();
            _messages.Clear();
            _sessionId = null;
            _selectedImages.Clear();
            _fileInputKey++;
            _errorMessage = null;

            try
            {
                var chatModule = await GetChatModuleAsync();
                await chatModule.InvokeVoidAsync("removeFromStorage", StorageKeyMessages);
                await chatModule.InvokeVoidAsync("removeFromStorage", StorageKeySessionId);
            }
            catch { }

            StateHasChanged();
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

        private async Task HandleImageSelectedAsync(InputFileChangeEventArgs args)
        {
            _errorMessage = null;

            var remainingSlots = AgentChatRequest.MaximumImageCount - _selectedImages.Count;
            if (remainingSlots == 0)
            {
                _errorMessage = $"You can attach up to {AgentChatRequest.MaximumImageCount} images per message.";
                return;
            }

            var files = args.GetMultipleFiles(args.FileCount);
            if (files.Count > remainingSlots)
            {
                _errorMessage = $"Only the first {remainingSlots} image{(remainingSlots == 1 ? string.Empty : "s")} was attached. The limit is {AgentChatRequest.MaximumImageCount} per message.";
            }

            foreach (var file in files.Take(remainingSlots))
            {
                if (!AgentChatImage.IsSupportedMediaType(file.ContentType))
                {
                    _errorMessage = "Attach PNG, JPEG, WebP, or GIF images only.";
                    continue;
                }

                if (file.Size > AgentChatImage.MaximumSizeInBytes)
                {
                    _errorMessage = "Each image must be 4 MB or smaller.";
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

                    _selectedImages.Add(new ChatImage(fileName, file.ContentType, buffer.ToArray()));
                }
                catch (IOException)
                {
                    _errorMessage = $"ZakaInsights could not read {file.Name}. Choose another image.";
                }
            }

            _fileInputKey++;
        }

        private void RemoveSelectedImage(ChatImage image)
        {
            if (ReferenceEquals(_previewImage, image))
            {
                _previewImage = null;
            }

            _selectedImages.Remove(image);
            _fileInputKey++;
            _errorMessage = null;
        }

        private void OpenImagePreview(ChatImage image)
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

        /// <summary>Converts markdown text to sanitised HTML for rendering.</summary>
        internal static string ToHtml(string markdown) =>
            Markdown.ToHtml(markdown, MarkdownPipeline);

        public async ValueTask DisposeAsync()
        {
            _responseCts?.Cancel();
            _responseCts?.Dispose();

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

        private enum Role { User, Assistant }

        private sealed class ChatMessage(
            Role role,
            string text,
            FinancialChatResponse? response = null,
            IReadOnlyList<ChatImage>? images = null)
        {
            public Role Role { get; } = role;
            public bool IsUser => Role == Role.User;
            public string Text { get; } = text;
            public FinancialChatResponse? Response { get; private set; } = response;
            public IReadOnlyList<ChatImage> Images { get; } = images ?? [];

            public void SetResponse(FinancialChatResponse response)
            {
                Response = response;
            }
        }

        private sealed record StoredMessage(
            bool IsUser,
            string Text,
            FinancialChatResponse? Response = null,
            IReadOnlyList<StoredImage>? Images = null);

        private sealed record StoredImage(string FileName, string MediaType);

        private sealed class ChatImage(string fileName, string mediaType, byte[]? data)
        {
            public string FileName { get; } = fileName;
            public string MediaType { get; } = mediaType;
            public byte[]? Data { get; } = data;
            public string? DataUrl => Data is null
                ? null
                : $"data:{MediaType};base64,{Convert.ToBase64String(Data)}";

            public AgentChatImage? ToRequest()
            {
                if (Data is null)
                {
                    return null;
                }

                return new AgentChatImage
                {
                    FileName = FileName,
                    MediaType = MediaType,
                    Data = Data
                };
            }
        }
    }
}
