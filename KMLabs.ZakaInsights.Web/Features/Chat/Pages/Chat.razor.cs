using KMLabs.ZakaInsights.Web.Clients;
using Markdig;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Web.Features.Chat.Pages
{
    public partial class Chat : IAsyncDisposable
    {
        private const string SessionIdPrefix = "[SESSION:";
        private const string SessionIdSuffix = "]";
        private const string StorageKeyMessages = "chat_messages";
        private const string StorageKeySessionId = "chat_session_id";

        private static readonly MarkdownPipeline MarkdownPipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .Build();

        [Inject] private IAgentClient AgentClient { get; set; } = default!;
        [Inject] private IJSRuntime JS { get; set; } = default!;

        private readonly List<ChatMessage> _messages = [];
        private string? _draftMessage;
        private string? _sessionId;
        private bool _isStreaming;
        private string? _errorMessage;
        private ElementReference _messagesContainer;
        private CancellationTokenSource? _streamCts;

        protected override void OnInitialized()
        {
            // Messages are loaded after first render when JS is available
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!firstRender)
            {
                return;
            }

            await RestoreFromStorageAsync();
            StateHasChanged();
        }

        private async Task RestoreFromStorageAsync()
        {
            try
            {
                _sessionId = await JS.InvokeAsync<string?>("chatStorage.load", StorageKeySessionId);

                var json = await JS.InvokeAsync<string?>("chatStorage.load", StorageKeyMessages);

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
                                m.Text));
                        }
                        return;
                    }
                }
            }
            catch
            {
                // Storage unavailable — fall through to default greeting
            }

            _messages.Add(new ChatMessage(
                Role.Assistant,
                "Hi, I'm your ZakaInsights assistant. Ask me anything about your finances — spending patterns, account balances, transaction history, and more."));
        }

        private async Task PersistToStorageAsync()
        {
            try
            {
                var stored = _messages.Select(m => new StoredMessage(m.IsUser, m.Text)).ToList();
                var json = JsonSerializer.Serialize(stored);
                await JS.InvokeVoidAsync("chatStorage.save", StorageKeyMessages, json);

                if (_sessionId is not null)
                {
                    await JS.InvokeVoidAsync("chatStorage.save", StorageKeySessionId, _sessionId);
                }
            }
            catch { }
        }

        private async Task SendMessageAsync()
        {
            var text = _draftMessage?.Trim();

            if (string.IsNullOrWhiteSpace(text) || _isStreaming)
            {
                return;
            }

            _draftMessage = null;
            _errorMessage = null;
            _messages.Add(new ChatMessage(Role.User, text));

            var assistantMessage = new ChatMessage(Role.Assistant, string.Empty);
            _messages.Add(assistantMessage);

            _streamCts = new CancellationTokenSource();
            _isStreaming = true;
            StateHasChanged();
            await ScrollToBottomAsync();

            try
            {
                await foreach (var chunk in AgentClient.StreamAsync(text, _sessionId, _streamCts.Token))
                {
                    if (chunk.StartsWith(SessionIdPrefix, StringComparison.Ordinal) &&
                        chunk.EndsWith(SessionIdSuffix, StringComparison.Ordinal))
                    {
                        _sessionId = chunk[SessionIdPrefix.Length..^SessionIdSuffix.Length];
                        continue;
                    }

                    assistantMessage.AppendChunk(chunk);
                    StateHasChanged();
                    await ScrollToBottomAsync();
                }

                await PersistToStorageAsync();
            }
            catch (OperationCanceledException)
            {
                // Partial response left as-is; persist what we have
                await PersistToStorageAsync();
            }
            catch (Exception ex)
            {
                _errorMessage = ex.Message;
                _messages.Remove(assistantMessage);
            }
            finally
            {
                _isStreaming = false;
                _streamCts?.Dispose();
                _streamCts = null;
                StateHasChanged();
                await ScrollToBottomAsync();
            }
        }

        private void CancelStream() => _streamCts?.Cancel();

        private async Task ClearConversationAsync()
        {
            _streamCts?.Cancel();
            _messages.Clear();
            _sessionId = null;
            _errorMessage = null;
            _messages.Add(new ChatMessage(
                Role.Assistant,
                "Conversation cleared. Ask me anything about your finances."));

            try
            {
                await JS.InvokeVoidAsync("chatStorage.remove", StorageKeyMessages);
                await JS.InvokeVoidAsync("chatStorage.remove", StorageKeySessionId);
            }
            catch { }
        }

        private async Task HandleKeyDownAsync(KeyboardEventArgs args)
        {
            if (args.Key == "Enter" && !args.ShiftKey)
            {
                await SendMessageAsync();
            }
        }

        private async Task ScrollToBottomAsync()
        {
            try
            {
                await JS.InvokeVoidAsync("scrollToBottom", _messagesContainer);
            }
            catch { }
        }

        /// <summary>Converts markdown text to sanitised HTML for rendering.</summary>
        internal static string ToHtml(string markdown) =>
            Markdown.ToHtml(markdown, MarkdownPipeline);

        public async ValueTask DisposeAsync()
        {
            _streamCts?.Cancel();
            _streamCts?.Dispose();
            await ValueTask.CompletedTask;
        }

        private enum Role { User, Assistant }

        private sealed class ChatMessage(Role role, string text)
        {
            public Role Role { get; } = role;
            public bool IsUser => Role == Role.User;
            public string Text { get; private set; } = text;

            public void AppendChunk(string chunk) => Text += chunk;
        }

        private sealed record StoredMessage(bool IsUser, string Text);
    }
}
