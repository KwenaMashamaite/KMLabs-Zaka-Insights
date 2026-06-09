using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using KMLabs.ZakaInsights.Web.Features.Auth.Models;
using Microsoft.AspNetCore.Components.Authorization;

namespace KMLabs.ZakaInsights.Web.Clients
{
    public sealed class ZakaInsightsClient : IZakaInsightsClient
    {
        private readonly HttpClient _httpClient;
        private readonly AuthenticationStateProvider _authenticationStateProvider;

        public ZakaInsightsClient(
            HttpClient httpClient,
            AuthenticationStateProvider authenticationStateProvider)
        {
            _httpClient = httpClient;
            _authenticationStateProvider = authenticationStateProvider;
        }

        public async Task<T> GetAsync<T>(string endpoint, CancellationToken ct = default)
        {
            EnsureConfigured();
            await AddBearerTokenAsync(ct);

            var response = await _httpClient.GetAsync(endpoint, ct);
            return await ReadDataAsync<T>(response, ct);
        }

        public async Task<TResponse> PostAsync<TRequest, TResponse>(
            string endpoint,
            TRequest request,
            CancellationToken ct = default)
        {
            EnsureConfigured();
            await AddBearerTokenAsync(ct);

            var response = await _httpClient.PostAsJsonAsync(endpoint, request, ct);
            return await ReadDataAsync<TResponse>(response, ct);
        }

        public async Task<TResponse> PutAsync<TRequest, TResponse>(
            string endpoint,
            TRequest request,
            CancellationToken ct = default)
        {
            EnsureConfigured();
            await AddBearerTokenAsync(ct);

            var response = await _httpClient.PutAsJsonAsync(endpoint, request, ct);
            return await ReadDataAsync<TResponse>(response, ct);
        }

        public async Task DeleteAsync(string endpoint, CancellationToken ct = default)
        {
            EnsureConfigured();
            await AddBearerTokenAsync(ct);

            var response = await _httpClient.DeleteAsync(endpoint, ct);
            await EnsureSuccessAsync(response, ct);
        }

        public Task<HttpResponseMessage> PostMultipartAsync(
            string endpoint,
            MultipartFormDataContent content,
            CancellationToken ct = default)
        {
            EnsureConfigured();

            return PostMultipartCoreAsync(endpoint, content, ct);
        }

        private async Task<HttpResponseMessage> PostMultipartCoreAsync(
            string endpoint,
            MultipartFormDataContent content,
            CancellationToken ct)
        {
            await AddBearerTokenAsync(ct);
            return await _httpClient.PostAsync(endpoint, content, ct);
        }

        private async Task AddBearerTokenAsync(CancellationToken ct)
        {
            var state = await _authenticationStateProvider.GetAuthenticationStateAsync();
            var token = state.User.FindFirst("access_token")?.Value;

            if (string.IsNullOrWhiteSpace(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization = null;
                return;
            }

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        private static async Task<T> ReadDataAsync<T>(HttpResponseMessage response, CancellationToken ct)
        {
            var body = await response.Content.ReadAsStringAsync(ct);

            if (string.IsNullOrWhiteSpace(body))
            {
                throw new InvalidOperationException(response.IsSuccessStatusCode
                    ? "The API returned an empty response."
                    : $"The API request failed with status {(int)response.StatusCode} ({response.ReasonPhrase}).");
            }

            var envelope = JsonSerializer.Deserialize<ApiEnvelope<T>>(
                body,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));

            if (envelope == null)
            {
                throw new InvalidOperationException("The API response could not be read.");
            }

            if (!response.IsSuccessStatusCode || !envelope.Success)
            {
                throw new InvalidOperationException(envelope.Message);
            }

            return envelope.Data
                ?? throw new InvalidOperationException("The API response did not include data.");
        }

        private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
        {
            var body = await response.Content.ReadAsStringAsync(ct);

            if (string.IsNullOrWhiteSpace(body))
            {
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException(
                        $"The API request failed with status {(int)response.StatusCode} ({response.ReasonPhrase}).");
                }

                return;
            }

            var envelope = JsonSerializer.Deserialize<ApiEnvelope<object>>(
                body,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));

            if (envelope == null)
            {
                throw new InvalidOperationException("The API response could not be read.");
            }

            if (!response.IsSuccessStatusCode || !envelope.Success)
            {
                throw new InvalidOperationException(envelope.Message);
            }
        }

        private void EnsureConfigured()
        {
            if (_httpClient.BaseAddress is null)
            {
                throw new InvalidOperationException("The API base URL is not configured.");
            }
        }
    }
}
