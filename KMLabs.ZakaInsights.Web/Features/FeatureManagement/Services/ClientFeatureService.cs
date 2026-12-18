using KMLabs.ZakaInsights.Web.Features.FeatureManagement.Models;
using KMLabs.ZakaInsights.Web.Clients;

namespace KMLabs.ZakaInsights.Web.Features.FeatureManagement.Services
{
    /// <summary>
    /// Loads client-visible feature states once for the current interactive user scope.
    /// </summary>
    public sealed class ClientFeatureService : IClientFeatureService, IDisposable
    {
        private readonly IZakaInsightsClient _client;
        private readonly SemaphoreSlim _loadLock = new(1, 1);
        private IReadOnlyDictionary<string, bool>? _featureStates;

        /// <summary>
        /// Creates a client feature service.
        /// </summary>
        /// <param name="client">The authenticated API client used to load feature states.</param>
        public ClientFeatureService(IZakaInsightsClient client)
        {
            _client = client;
        }

        /// <inheritdoc />
        public async Task<bool> IsEnabledAsync(string featureName, CancellationToken ct = default)
        {
            var states = await GetFeatureStatesAsync(ct);
            return states.TryGetValue(featureName, out var enabled) && enabled;
        }

        /// <inheritdoc />
        public async Task<IReadOnlySet<string>> GetExplicitlyDisabledFeaturesAsync(CancellationToken ct = default)
        {
            try
            {
                var states = await GetFeatureStatesAsync(ct);
                return states
                    .Where(state => !state.Value)
                    .Select(state => state.Key)
                    .ToHashSet(StringComparer.Ordinal);
            }
            catch (InvalidOperationException)
            {
                return new HashSet<string>(StringComparer.Ordinal);
            }
        }

        /// <summary>
        /// Releases resources used to coordinate feature-state loading.
        /// </summary>
        public void Dispose()
        {
            _loadLock.Dispose();
        }

        private async Task<IReadOnlyDictionary<string, bool>> GetFeatureStatesAsync(CancellationToken ct)
        {
            if (_featureStates != null)
            {
                return _featureStates;
            }

            await _loadLock.WaitAsync(ct);
            try
            {
                _featureStates ??= await LoadAsync(ct);
                return _featureStates;
            }
            finally
            {
                _loadLock.Release();
            }
        }

        private async Task<IReadOnlyDictionary<string, bool>> LoadAsync(CancellationToken ct)
        {
            var states = await _client.GetAsync<IReadOnlyCollection<AdvertisedFeatureState>>("api/features", ct);
            return states
                .Where(state => state is not null && !string.IsNullOrWhiteSpace(state.Name))
                .GroupBy(state => state.Name!, StringComparer.Ordinal)
                .Where(group => group.Count() == 1 && group.First().Enabled.HasValue)
                .ToDictionary(
                    group => group.Key,
                    group => group.First().Enabled.GetValueOrDefault(),
                    StringComparer.Ordinal);
        }
    }
}
