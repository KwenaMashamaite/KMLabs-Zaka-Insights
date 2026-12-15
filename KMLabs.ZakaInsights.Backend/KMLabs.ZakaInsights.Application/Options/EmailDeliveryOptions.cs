namespace KMLabs.ZakaInsights.Application.Options;

/// <summary>Configures application email delivery independently of the notification queue.</summary>
public sealed class EmailDeliveryOptions
{
    public const string SectionName = "Email";
    public const string Gmail = "Gmail";
    public const string Resend = "Resend";

    public string Provider { get; set; } = Gmail;
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
    public string ResendApiKey { get; set; } = string.Empty;
}
