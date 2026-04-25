namespace KMLabs.ZakaInsights.Web.Clients
{
    public interface IZakaInsightsClient
    {
        Task<HttpResponseMessage> PostMultipartAsync(
            string endpoint,
            MultipartFormDataContent content,
            CancellationToken ct = default);
    }
}
