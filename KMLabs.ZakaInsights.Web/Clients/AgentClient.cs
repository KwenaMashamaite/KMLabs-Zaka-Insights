using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.AspNetCore.Components.Authorization;
using KMLabs.ZakaInsights.Web.Auth;

namespace KMLabs.ZakaInsights.Web.Clients
{
    public sealed class AgentClient : IAgentClient
    {
        private readonly HttpClient _httpClient;
        private readonly AuthenticationStateProvider _authStateProvider;
        private readonly ISessionExpiryHandler _sessionExpiryHandler;

        public AgentClient(
            HttpClient httpClient,
            AuthenticationStateProvider authStateProvider,
            ISessionExpiryHandler sessionExpiryHandler)
        {
            _httpClient = httpClient;
            _authStateProvider = authStateProvider;
            _sessionExpiryHandler = sessionExpiryHandler;
        }

        /// <inheritdoc />
        public async Task<AgentChatResponse> SendAsync(
            string message,
            IReadOnlyList<AgentChatImage> images,
            string? sessionId,
            CancellationToken ct = default,
            Guid? turnId = null)
        {
            await AddBearerTokenAsync(ct);

            var request = new AgentChatRequest
            {
                Message = message,
                Images = images,
                SessionId = sessionId,
                TurnId = turnId
            };

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "api/agent/chat") { Content = JsonContent.Create(request) };
            httpRequest.Headers.Add("X-Zaka-Client-Origin", "web");
            httpRequest.Headers.Add(ChatTraceHeader, System.Diagnostics.ActivityTraceId.CreateRandom().ToHexString());
            using var response = await _httpClient.SendAsync(httpRequest, ct);

            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await _sessionExpiryHandler.HandleAsync();
                throw ChatError("Your session expired. Sign in again to continue.", ResponseTrace(response));
            }

            EnsureChatSuccess(response);
            try
            {
                return await response.Content.ReadFromJsonAsync<AgentChatResponse>(cancellationToken: ct)
                    ?? throw new JsonException();
            }
            catch (JsonException)
            {
                throw ChatError("ZakaInsights returned an invalid response. Please try again.", ResponseTrace(response));
            }
        }

        /// <inheritdoc />
        public async Task<AgentChatResponse> SendWithActivityAsync(
            string message,
            IReadOnlyList<AgentChatImage> images,
            string? sessionId,
            Action<string> onActivity,
            CancellationToken ct = default,
            Guid? turnId = null)
        {
            await AddBearerTokenAsync(ct);
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/agent/chat/stream")
            {
                Content = JsonContent.Create(new AgentChatRequest
                {
                    Message = message,
                    Images = images,
                    SessionId = sessionId,
                TurnId = turnId
                })
            };
            request.Headers.Accept.ParseAdd("application/x-ndjson");
            request.Headers.Add("X-Zaka-Client-Origin", "web");
            request.Headers.Add(ChatTraceHeader, System.Diagnostics.ActivityTraceId.CreateRandom().ToHexString());
            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (response.StatusCode is System.Net.HttpStatusCode.NotFound or System.Net.HttpStatusCode.MethodNotAllowed)
            {
                return await SendAsync(message, images, sessionId, ct, turnId);
            }

            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await _sessionExpiryHandler.HandleAsync();
                throw ChatError("Your session expired. Sign in again to continue.", ResponseTrace(response));
            }

            EnsureChatSuccess(response);
            if (response.Content.Headers.ContentType?.MediaType != "application/x-ndjson")
            {
                throw ChatError("Financial Chat returned an unexpected response.", ResponseTrace(response));
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var reader = new StreamReader(stream);
            while (await reader.ReadLineAsync(ct) is { } line)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                var item = JsonSerializer.Deserialize<FinancialChatStreamEvent>(line, JsonSerializerOptions.Web);
                if (item is { Kind: "activity", Stage: not null })
                {
                    onActivity(item.Stage);
                }
                else if (item is { Kind: "reply", Reply: not null })
                {
                    return item.Reply;
                }
                else if (item is { Kind: "error" })
                {
                    throw ChatError(item.StatusCode == 403
                        ? "Financial Chat is unavailable for this account."
                        : "Financial Chat could not complete the response. Please try again.",
                        IsTrace(item.TraceReference) ? item.TraceReference : ResponseTrace(response));
                }
            }

            throw ChatError("The connection ended before Financial Chat sent a reply.", ResponseTrace(response));
        }

        private const string ChatTraceHeader = "X-Zaka-Chat-Ref";

        private static string? ResponseTrace(HttpResponseMessage response) =>
            response.Headers.TryGetValues(ChatTraceHeader, out var values)
                ? values.FirstOrDefault(IsTrace) : null;

        private static bool IsTrace(string? value) => value is { Length: 32 } &&
            value.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f') && value.Any(c => c != '0');

        private static FinancialChatClientException ChatError(string message, string? reference) =>
            new(IsTrace(reference) ? $"{message} Support reference: {reference}." : message);

        private static void EnsureChatSuccess(HttpResponseMessage response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw ChatError(response.StatusCode == System.Net.HttpStatusCode.Forbidden
                    ? "Financial Chat is unavailable for this account."
                    : "Financial Chat couldn’t respond. Please try again.", ResponseTrace(response));
            }
        }

        /// <inheritdoc />
        public async Task<ChatDictationCapabilities> GetDictationCapabilitiesAsync(CancellationToken ct = default)
        {
            await AddBearerTokenAsync(ct);
            using var response = await _httpClient.GetAsync("api/agent/transcriptions/capabilities", ct);
            if (!response.IsSuccessStatusCode)
            {
                return new ChatDictationCapabilities(false, 0);
            }

            return await response.Content.ReadFromJsonAsync<ChatDictationCapabilities>(cancellationToken: ct)
                ?? new ChatDictationCapabilities(false, 0);
        }

        /// <inheritdoc />
        public async Task<ChatDictationResult> TranscribeAsync(Stream audio, CancellationToken ct = default)
        {
            await AddBearerTokenAsync(ct);
            using var content = new StreamContent(audio);
            content.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
            using var response = await _httpClient.PostAsync("api/agent/transcriptions", content, ct);
            if (!response.IsSuccessStatusCode)
            {
                var message = (int)response.StatusCode switch
                {
                    401 or 403 => "Your session cannot transcribe a recording. Check that you’re signed in.",
                    400 or 413 or 415 => "This recording could not be accepted. Start a shorter recording.",
                    422 => "No speech was detected. Start another recording.",
                    _ => "Couldn’t transcribe the recording. Check your connection and try again."
                };
                throw new HttpRequestException(message, null, response.StatusCode);
            }

            return await response.Content.ReadFromJsonAsync<ChatDictationResult>(cancellationToken: ct)
                ?? throw new InvalidOperationException("No transcription was returned.");
        }

        /// <inheritdoc />
        /// <inheritdoc />
        public async Task<FinancialChatTurnStatus> InterruptTurnAsync(Guid turnId, CancellationToken ct = default)
        {
            await AddBearerTokenAsync(ct);
            using var response = await _httpClient.PostAsync($"api/agent/turns/{turnId:D}/interrupt", null, ct);
            await EnsureSuccessAsync(response, ct);
            return await response.Content.ReadFromJsonAsync<FinancialChatTurnStatus>(cancellationToken: ct)
                ?? new FinancialChatTurnStatus("unknown");
        }

        /// <inheritdoc />
        public async Task<FinancialChatIdentity> GetIdentityAsync(CancellationToken ct = default)
        {
            await AddBearerTokenAsync(ct);
            using var response = await _httpClient.GetAsync("api/agent/identity", ct);
            await EnsureSuccessAsync(response, ct);
            return await response.Content.ReadFromJsonAsync<FinancialChatIdentity>(cancellationToken: ct)
                ?? throw new InvalidOperationException("Financial Chat did not return an assistant identity.");
        }

        public async Task<AgentChatHistoryState> GetHistoryAsync(CancellationToken ct = default)
        {
            await AddBearerTokenAsync(ct);
            using var response = await _httpClient.GetAsync("api/agent/sessions", ct);
            await EnsureSuccessAsync(response, ct);
            return await response.Content.ReadFromJsonAsync<AgentChatHistoryState>(cancellationToken: ct)
                ?? throw new InvalidOperationException("ZakaInsights returned invalid chat history.");
        }

        /// <inheritdoc />
        public async Task<AgentChatSession> GetSessionAsync(
            string sessionId,
            CancellationToken ct = default)
        {
            await AddBearerTokenAsync(ct);
            using var response = await _httpClient.GetAsync(
                $"api/agent/sessions/{Uri.EscapeDataString(sessionId)}",
                ct);
            await EnsureSuccessAsync(response, ct);
            return await response.Content.ReadFromJsonAsync<AgentChatSession>(cancellationToken: ct)
                ?? throw new InvalidOperationException("ZakaInsights returned an invalid conversation.");
        }

        /// <inheritdoc />
        public async Task UpdateSessionTitleAsync(
            string sessionId,
            string title,
            CancellationToken ct = default)
        {
            await AddBearerTokenAsync(ct);
            using var response = await _httpClient.PutAsJsonAsync(
                $"api/agent/sessions/{Uri.EscapeDataString(sessionId)}/title",
                new UpdateAgentChatSessionTitleRequest { Title = title },
                ct);
            await EnsureSuccessAsync(response, ct);
        }

        /// <inheritdoc />
        public async Task DeleteSessionAsync(string sessionId, CancellationToken ct = default)
        {
            await AddBearerTokenAsync(ct);
            using var response = await _httpClient.DeleteAsync(
                $"api/agent/sessions/{Uri.EscapeDataString(sessionId)}",
                ct);
            await EnsureSuccessAsync(response, ct);
        }

        /// <inheritdoc />
        public async Task<int> DeleteSessionRangeAsync(DeleteChatHistoryRangeRequest request, CancellationToken ct = default)
        {
            await AddBearerTokenAsync(ct);
            using var response = await _httpClient.PostAsJsonAsync("api/agent/sessions/delete-range", request, ct);
            await EnsureSuccessAsync(response, ct);
            var result = await response.Content.ReadFromJsonAsync<DeleteChatHistoryRangeResult>(cancellationToken: ct);
            if (result is null || result.DeletedCount < 0)
            {
                throw new InvalidOperationException("The saved chat deletion count was not confirmed.");
            }

            return result.DeletedCount;
        }

        /// <inheritdoc />
        public async Task<AgentWriteDecisionResult> DecideWriteAsync(string id, DecideAgentWriteApprovalRequest request,
            CancellationToken ct = default)
        {
            await AddBearerTokenAsync(ct);
            using var response = await _httpClient.PostAsJsonAsync(
                $"api/agent/approvals/{Uri.EscapeDataString(id)}/decision", request, ct);
            await EnsureSuccessAsync(response, ct);
            return await response.Content.ReadFromJsonAsync<AgentWriteDecisionResult>(cancellationToken: ct)
                ?? throw new InvalidOperationException("The write decision result was not confirmed.");
        }

        /// <inheritdoc />
        public async Task<AgentWriteGroupDecisionResult> DecideWriteGroupAsync(string id,
            DecideAgentWriteGroupRequest request, CancellationToken ct = default)
        {
            await AddBearerTokenAsync(ct);
            using var response = await _httpClient.PostAsJsonAsync(
                $"api/agent/approval-groups/{Uri.EscapeDataString(id)}/decision", request, ct);
            await EnsureSuccessAsync(response, ct);
            return await response.Content.ReadFromJsonAsync<AgentWriteGroupDecisionResult>(cancellationToken: ct)
                ?? throw new InvalidOperationException("The group decision result was not confirmed.");
        }

        private async Task AddBearerTokenAsync(CancellationToken ct)
        {
            var state = await _authStateProvider.GetAuthenticationStateAsync();
            var token = state.User.FindFirst("access_token")?.Value;

            _httpClient.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(token)
                ? null
                : new AuthenticationHeaderValue("Bearer", token);
        }

        private static async Task EnsureSuccessAsync(
            HttpResponseMessage response,
            CancellationToken ct)
        {
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            try
            {
                using var document = await JsonDocument.ParseAsync(
                    await response.Content.ReadAsStreamAsync(ct),
                    cancellationToken: ct);

                if (document.RootElement.TryGetProperty("message", out var message) &&
                    !string.IsNullOrWhiteSpace(message.GetString()))
                {
                    throw new InvalidOperationException(message.GetString());
                }
            }
            catch (JsonException)
            {
                // The fallback below provides a stable customer-facing message.
            }

            throw new InvalidOperationException("ZakaInsights could not complete that request. Please try again.");
        }
    }
}
