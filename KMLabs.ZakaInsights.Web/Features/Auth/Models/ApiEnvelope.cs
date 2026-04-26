namespace KMLabs.ZakaInsights.Web.Features.Auth.Models
{
    public sealed record ApiEnvelope<T>(
        bool Success,
        string Message,
        T? Data);
}
