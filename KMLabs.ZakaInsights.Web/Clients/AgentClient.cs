using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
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

        public async IAsyncEnumerable<string> StreamAsync(
            string message,
            string? sessionId,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            await AddBearerTokenAsync(ct);

            var request = new AgentChatRequest
            {
                Message = message,
                SessionId = sessionId
            };

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "api/agent/chat")
            {
                Content = JsonContent.Create(request)
            };

            httpRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

            using var response = await _httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead,
                ct);

            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await _sessionExpiryHandler.HandleAsync();
                throw new InvalidOperationException("Your session expired. Sign in again to continue.");
            }

            response.EnsureSuccessStatusCode();

            using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var reader = new StreamReader(stream);

            while (!ct.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(ct);

                if (line is null)
                {
                    break;
                }

                // SSE lines are prefixed with "data: "
                if (!line.StartsWith("data: ", StringComparison.Ordinal))
                {
                    continue;
                }

                var data = line["data: ".Length..];

                if (data == "[DONE]")
                {
                    break;
                }

                if (data.StartsWith("[ERROR]", StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(data["[ERROR] ".Length..]);
                }

                yield return data;
            }
        }

        private async Task AddBearerTokenAsync(CancellationToken ct)
        {
            var state = await _authStateProvider.GetAuthenticationStateAsync();
            var token = state.User.FindFirst("access_token")?.Value;

            _httpClient.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(token)
                ? null
                : new AuthenticationHeaderValue("Bearer", token);
        }
    }
}
