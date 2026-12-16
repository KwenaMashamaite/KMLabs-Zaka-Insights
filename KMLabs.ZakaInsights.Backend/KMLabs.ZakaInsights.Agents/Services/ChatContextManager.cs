using KMLabs.ZakaInsights.Agents.Context;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>Resolves the account's context policy and prepares a temporary view for the model.</summary>
public sealed class ChatContextManager
{
    private static readonly ChatContextStrategyOption Off = new(
        "off", "Off", "Use existing Financial Chat history behavior without a context window.");
    private readonly IUserSettingsService _userSettings;
    private readonly IOptionsMonitor<ChatContextOptions> _options;
    private readonly IReadOnlyDictionary<string, IChatContextStrategy> _strategies;

    /// <summary>Creates the resolver with the registered context strategies.</summary>
    /// <param name="userSettings">Reads and writes the authenticated user's preferences.</param>
    /// <param name="options">The administrator-controlled context policy.</param>
    /// <param name="strategies">The context strategies registered by the application.</param>
    public ChatContextManager(
        IUserSettingsService userSettings,
        IOptionsMonitor<ChatContextOptions> options,
        IEnumerable<IChatContextStrategy> strategies)
    {
        _userSettings = userSettings;
        _options = options;
        _strategies = strategies.ToDictionary(strategy => strategy.Option.Key, StringComparer.Ordinal);
    }

    /// <summary>Gets authoritative options and the currently effective account preference.</summary>
    /// <param name="ct">Stops reading settings when cancelled.</param>
    /// <returns>The available, selected and effective strategy.</returns>
    public async Task<ChatContextSettings> GetAsync(CancellationToken ct)
    {
        var selected = await _userSettings.GetChatContextStrategyKeyAsync(ct);
        return BuildSettings(selected, _options.CurrentValue);
    }

    /// <summary>Saves an available strategy without modifying any conversation records.</summary>
    /// <param name="key">The strategy key selected by the authenticated user.</param>
    /// <param name="ct">Stops the database update when cancelled.</param>
    /// <returns>Updated settings, or null when policy does not allow the requested strategy.</returns>
    public async Task<ChatContextSettings?> TrySaveAsync(string key, CancellationToken ct)
    {
        var policy = _options.CurrentValue;
        var available = BuildSettings(key, policy);
        if (!available.AvailableStrategies.Any(option => option.Key == key))
        {
            return null;
        }

        await _userSettings.UpdateChatContextStrategyKeyAsync(key, ct);
        return available;
    }

    /// <summary>Selects model-facing history while leaving storage and retention untouched.</summary>
    /// <param name="ownerUserId">The authenticated session owner.</param>
    /// <param name="sessionId">The owned session identifier.</param>
    /// <param name="history">Previously stored canonical history.</param>
    /// <param name="input">Messages being added for this invocation.</param>
    /// <param name="ct">Stops selection when cancellation is requested.</param>
    /// <returns>The permitted model-facing context, without editing stored messages.</returns>
    public async ValueTask<IReadOnlyList<ChatMessage>> SelectAsync(
        string ownerUserId,
        string sessionId,
        IReadOnlyList<ChatMessage> history,
        IEnumerable<ChatMessage> input,
        CancellationToken ct)
    {
        var policy = _options.CurrentValue;
        if (!IsEnabled(policy) || history.Count == 0)
        {
            return history;
        }

        var saved = await _userSettings.GetChatContextStrategyKeyAsync(ct);
        var settings = BuildSettings(saved, policy);
        if (!_strategies.TryGetValue(settings.EffectiveStrategyKey, out var strategy))
        {
            return history;
        }

        var inputCost = ChatContextTokenEstimate.ForMessages(input, policy.MediaTokenEstimate);
        var budget = Math.Max(0L, (long)policy.TokenLimit - policy.ResponseReserve - policy.SystemAndToolReserve - inputCost);
        return await strategy.SelectAsync(
            new ChatContextSelection(ownerUserId, sessionId, history, budget, policy.MediaTokenEstimate), ct);
    }

    private ChatContextSettings BuildSettings(string? saved, ChatContextOptions policy)
    {
        var enabled = IsEnabled(policy);
        var available = new List<ChatContextStrategyOption> { Off };
        if (enabled)
        {
            foreach (var key in policy.AllowedStrategyKeys ?? _strategies.Keys.ToArray())
            {
                if (_strategies.TryGetValue(key, out var strategy) && available.All(option => option.Key != key))
                {
                    available.Add(strategy.Option);
                }
            }
        }

        var selected = saved is not null && _strategies.ContainsKey(saved) ? saved : Off.Key;
        var effective = available.Any(option => option.Key == selected) ? selected : Off.Key;
        return new ChatContextSettings(enabled && available.Count > 1, selected, effective, available);
    }

    private static bool IsEnabled(ChatContextOptions policy)
    {
        return policy.Enabled && policy.MediaTokenEstimate > 0 && policy.ResponseReserve > 0 &&
            policy.SystemAndToolReserve > 0 && policy.TokenLimit > (long)policy.ResponseReserve + policy.SystemAndToolReserve;
    }
}
