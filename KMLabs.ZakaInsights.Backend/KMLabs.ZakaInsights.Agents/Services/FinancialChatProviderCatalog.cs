using KMLabs.ZakaInsights.Agents.Clients;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>Resolves the host-managed catalog and validates administrator selections against it.</summary>
public sealed class FinancialChatProviderCatalog(IOptions<AgentOptions> options, AgentProviderRegistry providers)
{
    private readonly AgentOptions _host = options.Value;

    /// <summary>Resolves the configured defaults, retaining existing explicit host overrides.</summary>
    public FinancialChatProviderChoice Host
    {
        get
        {
            var catalog = _host.ProviderCatalog;
            var providerKey = FirstConfigured(_host.Provider, catalog.DefaultProviderKey, AgentOptions.DefaultProvider)!;
            var provider = catalog.Providers.FirstOrDefault(candidate =>
                string.Equals(candidate.Key, providerKey, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(_host.Model))
            {
                return new(providerKey, _host.Model, null);
            }

            var model = string.Equals(providerKey, catalog.DefaultProviderKey, StringComparison.OrdinalIgnoreCase)
                ? provider?.Models.FirstOrDefault(candidate => candidate.Key == catalog.DefaultModelKey)
                : provider?.Models.FirstOrDefault();
            if (model is null || string.IsNullOrWhiteSpace(model.ModelId))
            {
                throw new InvalidOperationException("The host assistant provider has no configured default model.");
            }

            var effort = model.ReasoningEfforts.FirstOrDefault(candidate => candidate.Key == catalog.DefaultReasoningEffortKey);
            return new(providerKey, model.ModelId, effort?.Key);
        }
    }

    /// <summary>Gets the models configured by the host for adapters available in this deployment.</summary>
    public IReadOnlyList<FinancialChatProviderModel> GetModels()
    {
        var result = new List<FinancialChatProviderModel>();
        foreach (var provider in _host.ProviderCatalog.Providers)
        {
            var adapter = providers.Find(provider.Key);
            if (adapter is null) continue;
            foreach (var model in provider.Models)
            {
                if (string.IsNullOrWhiteSpace(model.Key) || string.IsNullOrWhiteSpace(model.ModelId) ||
                    !adapter.IsInteractiveModelAvailable(model.ModelId)) continue;
                result.Add(new(adapter.Key, model.ModelId, model.Name,
                    model.ReasoningEfforts.Select(effort => effort.Key).ToArray()));
            }
        }

        foreach (var adapter in providers.Providers)
        {
            if (adapter.GetLegacyInteractiveDeployment() is { Length: > 0 } deployment &&
                adapter.IsInteractiveModelAvailable(deployment) &&
                !result.Any(model => model.Provider == adapter.Key && model.Model == deployment))
            {
                result.Add(new(adapter.Key, deployment, "Configured Responses deployment", []));
            }
        }

        return result;
    }

    /// <summary>Checks a requested selection against this host's configured provider, model and allowed effort.</summary>
    public bool IsSupported(FinancialChatProviderChoice choice) =>
        choice.Provider is { Length: > 0 and <= 40 } &&
        choice.Model is { Length: > 0 and <= 120 } &&
        (choice.Reasoning is null or { Length: <= 20 }) &&
        GetModels().Any(model => string.Equals(model.Provider, choice.Provider, StringComparison.Ordinal) &&
            string.Equals(model.Model, choice.Model, StringComparison.Ordinal) &&
            (choice.Reasoning is null || model.ReasoningOptions.Contains(choice.Reasoning, StringComparer.Ordinal)));

    /// <summary>Returns the effective selection and available options without exposing host secrets.</summary>
    public FinancialChatProviderSettings Describe(FinancialChatProviderChoice? saved) =>
        new(saved is not null && IsSupported(saved) ? saved : Host, saved, GetModels());

    private static string? FirstConfigured(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();
}
