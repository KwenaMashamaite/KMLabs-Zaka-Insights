namespace KMLabs.ZakaInsights.DTOs.Email
{
    public sealed record EmailMessage(
        string ToEmail,
        string ToName,
        string Subject,
        string HtmlBody);
}
