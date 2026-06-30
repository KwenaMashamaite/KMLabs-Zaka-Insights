namespace KMLabs.Queueing.Options
{
    public sealed class RabbitMqConnectionOptions
    {
        public const string SectionName = "RabbitMq";

        public string HostName { get; set; } = null!;

        public int Port { get; set; }

        public string UserName { get; set; } = null!;

        public string Password { get; set; } = null!;

        public string VirtualHost { get; set; } = null!;

        public string ClientProvidedName { get; set; } = null!;
    }
}
