using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using KMLabs.ZakaInsights.Web.Features.Auth.Models;
using Microsoft.AspNetCore.Components.Authorization;
using KMLabs.ZakaInsights.Web.Auth;

namespace KMLabs.ZakaInsights.Web.Clients
{
    public sealed class ZakaInsightsClient : IZakaInsightsClient
    {
        private readonly HttpClient _httpClient;
        private readonly AuthenticationStateProvider _authenticationStateProvider;
        private readonly ISessionExpiryHandler _sessionExpiryHandler;

        public ZakaInsightsClient(
            HttpClient httpClient,
            AuthenticationStateProvider authenticationStateProvider,
            ISessionExpiryHandler sessionExpiryHandler)
        {
            _httpClient = httpClient;
            _authenticationStateProvider = authenticationStateProvider;
            _sessionExpiryHandler = sessionExpiryHandler;
        }

        public async Task<T> GetAsync<T>(string endpoint, CancellationToken ct = default)
        {
            EnsureConfigured();
            await AddBearerTokenAsync(ct);

            using var response = await SendAsync(() => _httpClient.GetAsync(endpoint, ct), ct);
            return await ReadDataAsync<T>(response, ct);
        }

        public async Task<byte[]> GetBytesAsync(string endpoint, CancellationToken ct = default)
        {
            EnsureConfigured();
            await AddBearerTokenAsync(ct);
            using var response = await SendAsync(() => _httpClient.GetAsync(endpoint, ct), ct);
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException($"The document request failed with status {(int)response.StatusCode}.");
            return await response.Content.ReadAsByteArrayAsync(ct);
        }

        public async Task<TResponse> PostAsync<TRequest, TResponse>(
            string endpoint,
            TRequest request,
            CancellationToken ct = default)
        {
            EnsureConfigured();
            await AddBearerTokenAsync(ct);

            using var response = await SendAsync(() => _httpClient.PostAsJsonAsync(endpoint, request, ct), ct);
            return await ReadDataAsync<TResponse>(response, ct);
        }

        public async Task<TResponse> PutAsync<TRequest, TResponse>(
            string endpoint,
            TRequest request,
            CancellationToken ct = default)
        {
            EnsureConfigured();
            await AddBearerTokenAsync(ct);

            using var response = await SendAsync(() => _httpClient.PutAsJsonAsync(endpoint, request, ct), ct);
            return await ReadDataAsync<TResponse>(response, ct);
        }

        public async Task DeleteAsync(string endpoint, CancellationToken ct = default)
        {
            EnsureConfigured();
            await AddBearerTokenAsync(ct);

            using var response = await SendAsync(() => _httpClient.DeleteAsync(endpoint, ct), ct);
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
            return await SendAsync(() => _httpClient.PostAsync(endpoint, content, ct), ct);
        }

        private async Task<HttpResponseMessage> SendAsync(
            Func<Task<HttpResponseMessage>> request,
            CancellationToken ct)
        {
            try
            {
                var response = await request();
                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    response.Dispose();
                    await _sessionExpiryHandler.HandleAsync();
                    throw new InvalidOperationException("Your session expired. Sign in again to continue.");
                }

                return response;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (TaskCanceledException ex)
            {
                throw new InvalidOperationException("The request timed out. Check your connection and try again.", ex);
            }
            catch (HttpRequestException ex)
            {
                throw new InvalidOperationException("ZakaInsights could not reach the API. Check your connection and try again.", ex);
            }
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
            var body = await ReadBodyAsync(response, ct);

            if (string.IsNullOrWhiteSpace(body))
            {
                throw new InvalidOperationException(response.IsSuccessStatusCode
                    ? "The API returned an empty response."
                    : $"The API request failed with status {(int)response.StatusCode} ({response.ReasonPhrase}).");
            }

            ApiEnvelope<T>? envelope;

            try
            {
                envelope = JsonSerializer.Deserialize<ApiEnvelope<T>>(
                    body,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web));
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException("The API returned a response that could not be read.", ex);
            }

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
            var body = await ReadBodyAsync(response, ct);

            if (string.IsNullOrWhiteSpace(body))
            {
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException(
                        $"The API request failed with status {(int)response.StatusCode} ({response.ReasonPhrase}).");
                }

                return;
            }

            ApiEnvelope<object>? envelope;

            try
            {
                envelope = JsonSerializer.Deserialize<ApiEnvelope<object>>(
                    body,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web));
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException("The API returned a response that could not be read.", ex);
            }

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

        private static async Task<string> ReadBodyAsync(HttpResponseMessage response, CancellationToken ct)
        {
            try
            {
                return await response.Content.ReadAsStringAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (TaskCanceledException ex)
            {
                throw new InvalidOperationException("The API response timed out. Check your connection and try again.", ex);
            }
            catch (HttpRequestException ex)
            {
                throw new InvalidOperationException("The API response could not be read. Check your connection and try again.", ex);
            }
        }
    }
}
