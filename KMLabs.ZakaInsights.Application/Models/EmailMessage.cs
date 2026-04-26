namespace KMLabs.ZakaInsights.Application.Models
{
    public sealed record EmailMessage(
        string ToEmail,
        string ToName,
        string Subject,
        string HtmlBody);
}
