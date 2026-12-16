using System.Text.Json;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Agents.Tools;

namespace KMLabs.ZakaInsights.Agents.Permissions;

/// <summary>Resolves the current account's grants from authenticated owner, catalog and stored restrictions.</summary>
public sealed class AgentPermissionService
{
    private readonly IUserSettingsService _settings;
    private readonly IInteractiveAgentUserContext _currentUser;
    private readonly AgentCapabilityCatalog _catalog;

    /// <summary>Creates the account-scoped permission resolver.</summary>
    /// <param name="settings">The authenticated preference store.</param>
    /// <param name="currentUser">The authenticated application request context.</param>
    /// <param name="catalog">The supported operations and secondary permissions.</param>
    public AgentPermissionService(IUserSettingsService settings, IInteractiveAgentUserContext currentUser, AgentCapabilityCatalog catalog)
    {
        _settings = settings;
        _currentUser = currentUser;
        _catalog = catalog;
    }

    /// <summary>Reads a fresh immutable grant set, with no retained snapshot or headless fallback.</summary>
    /// <param name="ct">Cancels the owned settings lookup.</param>
    /// <returns>The current grant set restricted to exact supported operations.</returns>
    public async Task<AgentPermissionSet> ResolveAsync(CancellationToken ct)
    {
        var owner = RequireAuthenticatedOwner();
        return Build(owner, await ReadPreferencesAsync(ct));
    }

    /// <summary>Reads the server catalog, explicit overrides, and effective permissions.</summary>
    /// <param name="ct">Cancels the owned settings lookup.</param>
    /// <returns>The current settings for both clients.</returns>
    public async Task<AgentToolPermissionsSettings> GetSettingsAsync(CancellationToken ct)
    {
        var owner = RequireAuthenticatedOwner();
        var preferences = await ReadPreferencesAsync(ct);
        return ToSettings(owner, preferences);
    }

    /// <summary>Saves recognized explicit restrictions and write opt-ins and recalculates effective permissions.</summary>
    /// <param name="scopes">The requested disabled scopes.</param>
    /// <param name="enabledWriteOperations">Exact supported write keys explicitly enabled, or null to preserve the existing opt-ins.</param>
    /// <param name="ct">Cancels the owned settings update.</param>
    /// <returns>Updated settings, or null when the request includes an invalid scope.</returns>
    public async Task<AgentToolPermissionsSettings?> TryUpdateAsync(IReadOnlyList<string>? scopes, IReadOnlyList<string>? enabledWriteOperations, CancellationToken ct)
    {
        var owner = RequireAuthenticatedOwner();
        if (scopes is null || scopes.Count > 128 || scopes.Any(scope => !IsKnownScope(scope)) ||
            (enabledWriteOperations is not null && (enabledWriteOperations.Count > 128 || enabledWriteOperations.Any(key => !IsSupportedWrite(key)))))
        {
            return null;
        }

        var previousWrites = enabledWriteOperations ?? (await ReadPreferencesAsync(ct)).EnabledWriteOperations;
        var preferences = new AgentToolPermissionPreferences(
            scopes.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(),
            previousWrites.Where(IsSupportedWrite).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray());
        await _settings.UpdateFinancialToolPermissionPreferencesAsync(JsonSerializer.Serialize(preferences), ct);
        return ToSettings(owner, preferences);
    }

    private string RequireAuthenticatedOwner()
    {
        var owner = _currentUser.AuthenticatedUserId;
        return !string.IsNullOrWhiteSpace(owner) ? owner : throw new UnauthorizedAccessException("Financial Chat requires an authenticated account.");
    }

    private async Task<AgentToolPermissionPreferences> ReadPreferencesAsync(CancellationToken ct)
    {
        var raw = await _settings.GetFinancialToolPermissionPreferencesAsync(ct);
        if (raw is null)
        {
            return new([], []);
        }

        using var json = JsonDocument.Parse(raw);
        if (json.RootElement.ValueKind == JsonValueKind.Array)
        {
            return new(json.RootElement.Deserialize<string[]>() ?? [], []);
        }

        var saved = json.RootElement.Deserialize<AgentToolPermissionPreferences>();
        if (saved is not { DisabledScopes: not null, EnabledWriteOperations: not null })
        {
            throw new InvalidOperationException("Stored Financial Chat permissions are unavailable.");
        }

        return saved;
    }

    private bool IsKnownScope(string key)
    {
        return key is not null && _catalog.Operations.Values.Any(operation =>
            operation.Key == key || operation.Capability == key || operation.SubArea == key);
    }

    private bool IsSupportedWrite(string key)
    {
        return key is not null && _catalog.GetKind(key) is AgentToolKind.Create or AgentToolKind.Update or AgentToolKind.Delete;
    }

    private AgentPermissionSet Build(string owner, AgentToolPermissionPreferences preferences)
    {
        var denied = preferences.DisabledScopes.ToHashSet(StringComparer.Ordinal);
        var enabled = preferences.EnabledWriteOperations.ToHashSet(StringComparer.Ordinal);
        var eligible = _catalog.Operations.Values.Where(operation =>
            !denied.Contains(operation.Capability) && !denied.Contains(operation.SubArea) && !denied.Contains(operation.Key) &&
            (_catalog.GetKind(operation.Key) == AgentToolKind.Read ||
                (IsSupportedWrite(operation.Key) && enabled.Contains(operation.Key))))
            .Select(operation => operation.Key).ToHashSet(StringComparer.Ordinal);
        bool changed;
        do
        {
            changed = eligible.RemoveWhere(key => _catalog.GetRequirements(key).Any(dependency => !eligible.Contains(dependency))) != 0;
        }
        while (changed);

        return new AgentPermissionSet(owner, eligible, _catalog);
    }

    private AgentToolPermissionsSettings ToSettings(string owner, AgentToolPermissionPreferences preferences)
    {
        var effective = Build(owner, preferences);
        return new AgentToolPermissionsSettings(
            preferences.DisabledScopes,
            _catalog.Operations.Values.OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(operation => operation with { Allowed = effective.Allows(operation.Key) }).ToArray(),
            preferences.EnabledWriteOperations.Where(IsSupportedWrite).ToArray());
    }
}
