namespace KMLabs.Notifications.Options
{
    public sealed class EmailOptions
    {
        public const string SectionName = "Email";

        public string FromAddress { get; set; } = null!;

        public string FromName { get; set; } = null!;

        public SmtpEmailOptions Smtp { get; set; } = null!;
    }
}
