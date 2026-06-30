namespace KMLabs.Notifications.Options
{
    public sealed class EmailQueueOptions
    {
        public const string SectionName = "EmailQueue";

        public string QueueName { get; set; } = null!;

        public int MaxRetries { get; set; }

        public int RetryDelaySeconds { get; set; }
    }
}
