using KMLabs.ZakaInsights.DTOs.Agent;
using KMLabs.ZakaInsights.Web.Clients;
using Markdig;
using Microsoft.AspNetCore.Components;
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

            await chatModule.InvokeVoidAsync("attachComposer", "chat-message-input");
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
                                m.Response));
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
                    .Select(message => new StoredMessage(message.IsUser, message.Text, message.Response))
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

            if (string.IsNullOrWhiteSpace(text) || _isResponding)
            {
                return;
            }

            _draftMessage = null;
            _errorMessage = null;
            _messages.Add(new ChatMessage(Role.User, text));

            var assistantMessage = new ChatMessage(Role.Assistant, string.Empty);
            _messages.Add(assistantMessage);

            _responseCts = new CancellationTokenSource();
            _isResponding = true;
            StateHasChanged();
            await ScrollToBottomAsync();

            try
            {
                var result = await AgentClient.SendAsync(text, _sessionId, _responseCts.Token);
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
            FinancialChatResponse? response = null)
        {
            public Role Role { get; } = role;
            public bool IsUser => Role == Role.User;
            public string Text { get; } = text;
            public FinancialChatResponse? Response { get; private set; } = response;

            public void SetResponse(FinancialChatResponse response)
            {
                Response = response;
            }
        }

        private sealed record StoredMessage(
            bool IsUser,
            string Text,
            FinancialChatResponse? Response = null);
    }
}
