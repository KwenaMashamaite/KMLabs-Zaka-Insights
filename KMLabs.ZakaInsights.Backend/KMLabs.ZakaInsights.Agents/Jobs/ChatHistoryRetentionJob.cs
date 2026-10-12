using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Agents.Jobs
{
    /// <summary>
    /// Periodically removes persistent AI conversations outside each user's retention period.
    /// </summary>
    public sealed class ChatHistoryRetentionJob : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ChatHistoryOptions _options;
        private readonly ILogger<ChatHistoryRetentionJob> _logger;

        /// <summary>
        /// Creates the scheduled cleanup job that enforces each user's persistent chat retention policy.
        /// </summary>
        /// <param name="scopeFactory">Creates scopes used to resolve the configured history service for each cleanup run.</param>
        /// <param name="options">Provides the persistence switch and cleanup interval.</param>
        /// <param name="logger">Records cleanup failures without stopping subsequent scheduled runs.</param>
        public ChatHistoryRetentionJob(
            IServiceScopeFactory scopeFactory,
            IOptions<ChatHistoryOptions> options,
            ILogger<ChatHistoryRetentionJob> logger)
        {
            _scopeFactory = scopeFactory;
            _options = options.Value;
            _logger = logger;
        }

        /// <inheritdoc />
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_options.PersistentStorageEnabled)
            {
                return;
            }

            using var timer = new PeriodicTimer(_options.CleanupInterval);
            await DeleteExpiredAsync(stoppingToken);
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await DeleteExpiredAsync(stoppingToken);
            }
        }

        private async Task DeleteExpiredAsync(CancellationToken ct)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IChatHistoryService>();
                await service.DeleteAllExpiredAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Persistent chat history cleanup failed.");
            }
        }
    }
}
