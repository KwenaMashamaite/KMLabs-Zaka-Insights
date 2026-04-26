namespace KMLabs.ZakaInsights.Application.Options
{
    public sealed class EmailOptions
    {
        public const string SectionName = "Email";

        public string FromAddress { get; set; } = string.Empty;

        public string FromName { get; set; } = string.Empty;

        public SmtpEmailOptions Smtp { get; set; } = new();
    }
}
