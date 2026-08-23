namespace KMLabs.ZakaInsights.Application.Options
{
    public sealed class GoogleAuthenticationOptions
    {
        public const string SectionName = "Authentication:Google";

        public string ClientId { get; set; } = string.Empty;
    }
}
