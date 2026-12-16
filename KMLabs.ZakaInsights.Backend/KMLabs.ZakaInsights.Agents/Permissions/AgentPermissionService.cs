using System.Text.Json;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DTOs.Settings;

namespace KMLabs.ZakaInsights.Agents.Permissions;

/// <summary>Resolves the current account's read grants from authenticated owner, catalog and stored restrictions.</summary>
public sealed class AgentPermissionService
{
    private readonly IUserSettingsService _settings;
    private readonly IInteractiveAgentUserContext _currentUser;

    /// <summary>Creates the account-scoped permission resolver.</summary>
    /// <param name="settings">The authenticated preference store.</param>
    /// <param name="currentUser">The authenticated application request context.</param>
    public AgentPermissionService(IUserSettingsService settings, IInteractiveAgentUserContext currentUser)
    {
        _settings = settings;
        _currentUser = currentUser;
    }

    /// <summary>Reads a fresh immutable grant set, with no retained snapshot or headless fallback.</summary>
    /// <param name="ct">Cancels the owned settings lookup.</param>
    /// <returns>The current grant set restricted to supported read operations.</returns>
    public async Task<AgentPermissionSet> ResolveAsync(CancellationToken ct)
    {
        var owner = RequireAuthenticatedOwner();
        return Build(owner, await ReadDisabledAsync(ct));
    }

    /// <summary>Reads the server catalog, explicit overrides, and effective permissions.</summary>
    /// <param name="ct">Cancels the owned settings lookup.</param>
    /// <returns>The current settings for both clients.</returns>
    public async Task<AgentToolPermissionsSettings> GetSettingsAsync(CancellationToken ct)
    {
        var owner = RequireAuthenticatedOwner();
        var disabled = await ReadDisabledAsync(ct);
        return ToSettings(owner, disabled);
    }

    /// <summary>Saves only recognized explicit restrictions and recalculates effective permissions.</summary>
    /// <param name="scopes">The requested disabled scopes.</param>
    /// <param name="ct">Cancels the owned settings update.</param>
    /// <returns>Updated settings, or null when the request includes an invalid scope.</returns>
    public async Task<AgentToolPermissionsSettings?> TryUpdateAsync(IReadOnlyList<string>? scopes, CancellationToken ct)
    {
        var owner = RequireAuthenticatedOwner();
        if (scopes is null || scopes.Count > 128 || scopes.Any(scope => !IsKnownScope(scope)))
        {
            return null;
        }

        var disabled = scopes.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        await _settings.UpdateDisabledFinancialToolScopesAsync(JsonSerializer.Serialize(disabled), ct);
        return ToSettings(owner, disabled);
    }

    private string RequireAuthenticatedOwner()
    {
        var owner = _currentUser.AuthenticatedUserId;
        return !string.IsNullOrWhiteSpace(owner) ? owner : throw new UnauthorizedAccessException("Financial Chat requires an authenticated account.");
    }

    private async Task<string[]> ReadDisabledAsync(CancellationToken ct)
    {
        var raw = await _settings.GetDisabledFinancialToolScopesAsync(ct);
        if (raw is null)
        {
            return [];
        }

        return JsonSerializer.Deserialize<string[]>(raw) ?? throw new InvalidOperationException("Stored Financial Chat permissions are unavailable.");
    }

    private static bool IsKnownScope(string key)
    {
        return key is not null && AgentCapabilityCatalog.Operations.Values.Any(operation =>
            operation.Key == key || operation.Capability == key || operation.SubArea == key);
    }

    private static AgentPermissionSet Build(string owner, IEnumerable<string> disabled)
    {
        var denied = disabled.ToHashSet(StringComparer.Ordinal);
        var eligible = AgentCapabilityCatalog.Operations.Values.Where(operation =>
            !denied.Contains(operation.Capability) && !denied.Contains(operation.SubArea) && !denied.Contains(operation.Key))
            .Select(operation => operation.Key).ToHashSet(StringComparer.Ordinal);
        bool changed;
        do
        {
            changed = eligible.RemoveWhere(key => AgentCapabilityCatalog.GetRequirements(key).Any(dependency => !eligible.Contains(dependency))) != 0;
        }
        while (changed);

        return new AgentPermissionSet(owner, eligible);
    }

    private static AgentToolPermissionsSettings ToSettings(string owner, string[] disabled)
    {
        var effective = Build(owner, disabled);
        return new AgentToolPermissionsSettings(
            disabled,
            AgentCapabilityCatalog.Operations.Values.OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(operation => operation with { Allowed = effective.Allows(operation.Key) }).ToArray());
    }
}
