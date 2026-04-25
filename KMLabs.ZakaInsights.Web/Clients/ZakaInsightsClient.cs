namespace KMLabs.ZakaInsights.Web.Clients
{
    public sealed class ZakaInsightsClient : IZakaInsightsClient
    {
        private readonly HttpClient _httpClient;

        public ZakaInsightsClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public Task<HttpResponseMessage> PostMultipartAsync(
            string endpoint,
            MultipartFormDataContent content,
            CancellationToken ct = default)
        {
            if (_httpClient.BaseAddress is null)
            {
                throw new InvalidOperationException("The API base URL is not configured.");
            }

            return _httpClient.PostAsync(endpoint, content, ct);
        }
    }
}
