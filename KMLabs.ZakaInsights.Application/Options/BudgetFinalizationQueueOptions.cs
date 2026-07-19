namespace KMLabs.ZakaInsights.Application.Options;

/// <summary>
/// Configures queued finalized-budget document and notification processing.
/// </summary>
public sealed class BudgetFinalizationQueueOptions
{
    /// <summary>
    /// The configuration section name for budget finalization queue settings.
    /// </summary>
    public const string SectionName = "BudgetFinalizationQueue";

    /// <summary>
    /// Gets or sets the RabbitMQ queue name.
    /// </summary>
    public string QueueName { get; set; } = null!;

    /// <summary>
    /// Gets or sets the maximum number of processing retries before dead-lettering.
    /// </summary>
    public int MaxRetries { get; set; }

    /// <summary>
    /// Gets or sets the delay between processing retries, in seconds.
    /// </summary>
    public int RetryDelaySeconds { get; set; }
}
