using KMLabs.ZakaInsights.Web.Clients;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace KMLabs.ZakaInsights.Web.Features.Chat.Pages
{
    public partial class Chat : IAsyncDisposable
    {
        // Matches AgentRunnerService.SessionIdPrefix / SessionIdSuffix
        private const string SessionIdPrefix = "[SESSION:";
        private const string SessionIdSuffix = "]";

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
            _messages.Add(new ChatMessage(
                Role.Assistant,
                "Hi, I'm your ZakaInsights assistant. Ask me anything about your finances — spending patterns, account balances, transaction history, and more."));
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

            // Add a placeholder for the streaming assistant response
            var assistantMessage = new ChatMessage(Role.Assistant, string.Empty);
            _messages.Add(assistantMessage);

            _isStreaming = true;
            StateHasChanged();
            await ScrollToBottomAsync();

            _streamCts = new CancellationTokenSource();

            try
            {
                await foreach (var chunk in AgentClient.StreamAsync(text, _sessionId, _streamCts.Token))
                {
                    // The final sentinel carries the session ID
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
            }
            catch (OperationCanceledException)
            {
                // User cancelled — leave the partial response as-is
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

        private void CancelStream()
        {
            _streamCts?.Cancel();
        }

        private void ClearConversation()
        {
            _streamCts?.Cancel();
            _messages.Clear();
            _sessionId = null;
            _errorMessage = null;
            _messages.Add(new ChatMessage(
                Role.Assistant,
                "Conversation cleared. Ask me anything about your finances."));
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
            catch
            {
                // JS interop may not be available during prerender — ignore
            }
        }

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
            public bool IsStreaming { get; private set; }

            public void AppendChunk(string chunk)
            {
                Text += chunk;
                IsStreaming = true;
            }

            public void MarkComplete() => IsStreaming = false;
        }
    }
}
