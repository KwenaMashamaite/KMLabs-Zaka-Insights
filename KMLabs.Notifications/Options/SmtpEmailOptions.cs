namespace KMLabs.Notifications.Options
{
    public sealed class SmtpEmailOptions
    {
        public string Host { get; set; } = null!;

        public int Port { get; set; }

        public bool EnableSsl { get; set; }

        public string Username { get; set; } = null!;

        public string Password { get; set; } = null!;
    }
}
