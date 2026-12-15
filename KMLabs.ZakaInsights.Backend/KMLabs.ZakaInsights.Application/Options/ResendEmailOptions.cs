namespace KMLabs.ZakaInsights.Application.Options;

/// <summary>Resend-only configuration bound from the shared Email section.</summary>
public sealed class ResendEmailOptions
{
    public string ResendApiKey { get; set; } = string.Empty;
}
