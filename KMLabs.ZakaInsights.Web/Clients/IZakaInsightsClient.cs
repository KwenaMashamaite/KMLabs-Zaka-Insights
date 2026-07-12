namespace KMLabs.ZakaInsights.Web.Clients
{
    public interface IZakaInsightsClient
    {
        Task<T> GetAsync<T>(
            string endpoint,
            CancellationToken ct = default);

        Task<byte[]> GetBytesAsync(string endpoint, CancellationToken ct = default);

        Task<TResponse> PostAsync<TRequest, TResponse>(
            string endpoint,
            TRequest request,
            CancellationToken ct = default);

        Task<TResponse> PutAsync<TRequest, TResponse>(
            string endpoint,
            TRequest request,
            CancellationToken ct = default);

        Task DeleteAsync(
            string endpoint,
            CancellationToken ct = default);

        Task<HttpResponseMessage> PostMultipartAsync(
            string endpoint,
            MultipartFormDataContent content,
            CancellationToken ct = default);
    }
}
