namespace KMLabs.Queueing.Options
{
    public sealed class QueueRetryOptions
    {
        public int MaxRetries { get; set; }

        public TimeSpan RetryDelay { get; set; }
    }
}
