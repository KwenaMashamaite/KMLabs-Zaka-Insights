namespace KMLabs.ZakaInsights.Web.Features.Documents.Models
{
    public sealed record StatementProviderOption(
        string Id,
        string Name,
        string Description,
        string Endpoint,
        string SingleFileEndpoint);
}
