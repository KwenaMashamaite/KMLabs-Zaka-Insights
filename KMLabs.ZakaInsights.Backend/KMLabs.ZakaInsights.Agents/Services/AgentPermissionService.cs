using System.Text.Json;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.DataAccess.Chat.Context;
using KMLabs.ZakaInsights.DataAccess.Chat.Entities;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.Agents.Services
{
    /// <summary>
    /// Resolves and persists agent tool permissions against the authoritative capability catalog. The
    /// default for any sub-area without a saved grant is read-only (reads allowed, writes denied).
    /// </summary>
    public sealed class AgentPermissionService : IAgentPermissionService
    {
        private readonly ChatDbContext _dbContext;
        private readonly AuthDbContext _authDbContext;
        private readonly SettingsDbContext _legacySettings;
        private readonly IAgentToolAuthorizationPolicy _authorizationPolicy;

        /// <summary>Initializes a new instance of the <see cref="AgentPermissionService"/> class.</summary>
        /// <param name="dbContext">The context used to persist permission grants.</param>
        /// <param name="authDbContext">The context used to enforce the account's maximum role access.</param>
        /// <param name="legacySettings">Reads prior explicit read denials until replaced by normalized grants.</param>
        /// <param name="authorizationPolicy">Applies the role-based ceiling to requested tool grants.</param>
        public AgentPermissionService(
            ChatDbContext dbContext,
            AuthDbContext authDbContext,
            SettingsDbContext legacySettings,
            IAgentToolAuthorizationPolicy authorizationPolicy)
        {
            _dbContext = dbContext;
            _authDbContext = authDbContext;
            _legacySettings = legacySettings;
            _authorizationPolicy = authorizationPolicy;
        }

        /// <inheritdoc />
        public async Task<AgentPermissionSet> GetPermissionSetAsync(
            string ownerUserId,
            CancellationToken ct = default)
        {
            var saved = await LoadSavedAsync(ownerUserId, ct);
            var savedOperations = await LoadSavedOperationsAsync(ownerUserId, ct);
            var role = await GetRoleAsync(ownerUserId, ct);
            var grants = new Dictionary<(string, string), (bool, bool)>();

            foreach (var capability in AgentCapabilityCatalog.All)
            {
                foreach (var subArea in capability.SubAreas)
                {
                    var (read, write) = ResolveGrant(
                        capability.Key,
                        subArea,
                        saved,
                        role);
                    grants[(capability.Key, subArea.Key)] = (read, write);
                }
            }

            var operationGrants = savedOperations.ToDictionary(
                pair => pair.Key,
                pair => pair.Value.IsAllowed);
            return new AgentPermissionSet(grants, operationGrants);
        }

        /// <inheritdoc />
        public async Task<AgentPermissionSettings> GetSettingsAsync(
            string ownerUserId,
            CancellationToken ct = default)
        {
            var saved = await LoadSavedAsync(ownerUserId, ct);
            var savedOperations = await LoadSavedOperationsAsync(ownerUserId, ct);
            var role = await GetRoleAsync(ownerUserId, ct);
            return BuildSettings(saved, savedOperations, role);
        }

        /// <inheritdoc />
        public async Task<AgentPermissionSettings> SaveSettingsAsync(
            string ownerUserId,
            SaveAgentPermissionsRequest request,
            CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(ownerUserId);
            ArgumentNullException.ThrowIfNull(request);

            var role = await GetRoleAsync(ownerUserId, ct);
            var (desired, desiredOperations) = Validate(request, role);

            var existing = await _dbContext.AgentToolPermissions
                .Where(permission => permission.OwnerUserId == ownerUserId)
                .ToListAsync(ct);

            var existingByKey = existing.ToDictionary(
                permission => (permission.CapabilityKey, permission.SubAreaKey));
            var now = DateTime.UtcNow;

            foreach (var ((capabilityKey, subAreaKey), (canRead, canWrite)) in desired)
            {
                if (existingByKey.TryGetValue((capabilityKey, subAreaKey), out var row))
                {
                    if (row.CanRead != canRead || row.CanWrite != canWrite)
                    {
                        row.CanRead = canRead;
                        row.CanWrite = canWrite;
                        row.UpdatedAt = now;
                    }
                }
                else
                {
                    _dbContext.AgentToolPermissions.Add(new AgentToolPermission
                    {
                        OwnerUserId = ownerUserId,
                        CapabilityKey = capabilityKey,
                        SubAreaKey = subAreaKey,
                        CanRead = canRead,
                        CanWrite = canWrite,
                        UpdatedAt = now
                    });
                }
            }

            var existingOperations = await _dbContext.AgentToolOperationPermissions
                .Where(permission => permission.OwnerUserId == ownerUserId)
                .ToListAsync(ct);
            var existingOperationsByKey = existingOperations.ToDictionary(
                permission => (
                    permission.CapabilityKey,
                    permission.SubAreaKey,
                    permission.OperationKey));

            foreach (var ((capabilityKey, subAreaKey, operationKey), isAllowed) in desiredOperations)
            {
                if (existingOperationsByKey.TryGetValue(
                    (capabilityKey, subAreaKey, operationKey),
                    out var row))
                {
                    if (row.IsAllowed != isAllowed)
                    {
                        row.IsAllowed = isAllowed;
                        row.UpdatedAt = now;
                    }
                }
                else
                {
                    _dbContext.AgentToolOperationPermissions.Add(new AgentToolOperationPermission
                    {
                        OwnerUserId = ownerUserId,
                        CapabilityKey = capabilityKey,
                        SubAreaKey = subAreaKey,
                        OperationKey = operationKey,
                        IsAllowed = isAllowed,
                        UpdatedAt = now
                    });
                }
            }

            await _dbContext.SaveChangesAsync(ct);
            return await GetSettingsAsync(ownerUserId, ct);
        }

        private async Task<Dictionary<(string, string), AgentToolPermission>> LoadSavedAsync(
            string ownerUserId,
            CancellationToken ct)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(ownerUserId);
            var rows = await _dbContext.AgentToolPermissions
                .AsNoTracking()
                .Where(permission => permission.OwnerUserId == ownerUserId)
                .ToListAsync(ct);

            var result = rows.ToDictionary(row => (row.CapabilityKey, row.SubAreaKey));
            var legacy = await ReadLegacyDenialsAsync(ownerUserId, ct);
            foreach (var capability in AgentCapabilityCatalog.All)
            {
                foreach (var subArea in capability.SubAreas)
                {
                    if (legacy.Contains(capability.Key) || legacy.Contains($"{capability.Key}/{subArea.Key}"))
                    {
                        result.TryAdd((capability.Key, subArea.Key), new AgentToolPermission
                        {
                            OwnerUserId = ownerUserId, CapabilityKey = capability.Key, SubAreaKey = subArea.Key
                        });
                    }
                }
            }
            return result;
        }

        private async Task<Dictionary<(string, string, string), AgentToolOperationPermission>>
            LoadSavedOperationsAsync(string ownerUserId, CancellationToken ct)
        {
            var rows = await _dbContext.AgentToolOperationPermissions
                .AsNoTracking()
                .Where(permission => permission.OwnerUserId == ownerUserId)
                .ToListAsync(ct);

            var result = rows.ToDictionary(row => (row.CapabilityKey, row.SubAreaKey, row.OperationKey));
            var legacy = await ReadLegacyDenialsAsync(ownerUserId, ct);
            foreach (var area in AgentCapabilityCatalog.All)
            {
                foreach (var subArea in area.SubAreas)
                {
                    foreach (var operation in subArea.Operations)
                    {
                        if (legacy.Contains($"{area.Key}/{subArea.Key}/{operation.Key}"))
                        {
                            result.TryAdd((area.Key, subArea.Key, operation.Key), new AgentToolOperationPermission
                            {
                                OwnerUserId = ownerUserId, CapabilityKey = area.Key, SubAreaKey = subArea.Key,
                                OperationKey = operation.Key, IsAllowed = false
                            });
                        }
                    }
                }
            }
            return result;
        }

        private (bool Read, bool Write) ResolveGrant(
            string capabilityKey,
            AgentSubAreaDescriptor subArea,
            IReadOnlyDictionary<(string, string), AgentToolPermission> saved,
            AgentRole role)
        {
            var supportsRead = subArea.SupportsRead
                && _authorizationPolicy.Allows(
                    role,
                    capabilityKey,
                    subArea.Key,
                    AgentPermissionKind.Read);
            var supportsWrite = subArea.SupportsWrite
                && _authorizationPolicy.Allows(
                    role,
                    capabilityKey,
                    subArea.Key,
                    AgentPermissionKind.Write);
            if (saved.TryGetValue((capabilityKey, subArea.Key), out var row))
            {
                // A saved grant can never exceed what the sub-area supports.
                return (supportsRead && row.CanRead, supportsWrite && row.CanWrite);
            }

            // Default: read-only where reads exist, writes always denied.
            return (supportsRead, false);
        }

        private AgentPermissionSettings BuildSettings(
            IReadOnlyDictionary<(string, string), AgentToolPermission> saved,
            IReadOnlyDictionary<(string, string, string), AgentToolOperationPermission> savedOperations,
            AgentRole role)
        {
            var capabilities = new List<AgentCapabilityPermission>(AgentCapabilityCatalog.All.Count);

            foreach (var capability in AgentCapabilityCatalog.All)
            {
                var subAreas = new List<AgentSubAreaPermission>(capability.SubAreas.Count);
                foreach (var subArea in capability.SubAreas)
                {
                    var supportsRead = subArea.SupportsRead
                        && _authorizationPolicy.Allows(
                            role,
                            capability.Key,
                            subArea.Key,
                            AgentPermissionKind.Read);
                    var supportsWrite = subArea.SupportsWrite
                        && _authorizationPolicy.Allows(
                            role,
                            capability.Key,
                            subArea.Key,
                            AgentPermissionKind.Write);
                    var (read, write) = ResolveGrant(
                        capability.Key,
                        subArea,
                        saved,
                        role);
                    var operations = subArea.Operations
                        .Select(operation => BuildOperationSettings(
                            capability.Key,
                            subArea.Key,
                            operation,
                            savedOperations,
                            role,
                            read,
                            write))
                        .ToList();
                    subAreas.Add(new AgentSubAreaPermission
                    {
                        Key = subArea.Key,
                        Name = subArea.Name,
                        Description = subArea.Description,
                        SupportsRead = supportsRead,
                        SupportsWrite = supportsWrite,
                        CanRead = read,
                        CanWrite = write,
                        Operations = operations
                    });
                }

                capabilities.Add(new AgentCapabilityPermission
                {
                    Key = capability.Key,
                    Name = capability.Name,
                    Description = capability.Description,
                    AccessLevel = DeriveAccessLevel(capability, subAreas).ToString(),
                    SubAreas = subAreas
                });
            }

            return new AgentPermissionSettings { Capabilities = capabilities };
        }

        private AgentOperationPermission BuildOperationSettings(
            string capabilityKey,
            string subAreaKey,
            AgentOperationDescriptor operation,
            IReadOnlyDictionary<(string, string, string), AgentToolOperationPermission> savedOperations,
            AgentRole role,
            bool parentRead,
            bool parentWrite)
        {
            var supported = _authorizationPolicy.Allows(
                role,
                capabilityKey,
                subAreaKey,
                operation.Kind);
            var isConfigured = savedOperations.TryGetValue(
                (capabilityKey, subAreaKey, operation.Key),
                out var saved);
            var isAllowed = supported && (isConfigured ? saved!.IsAllowed : operation.Kind == AgentPermissionKind.Read);
            var parentAllowed = operation.Kind == AgentPermissionKind.Read
                ? parentRead
                : parentWrite;

            return new AgentOperationPermission
            {
                Key = operation.Key,
                Name = operation.Name,
                Description = operation.Description,
                Kind = operation.Kind.ToString().ToLowerInvariant(),
                IsSupported = supported,
                IsAllowed = isAllowed,
                IsConfigured = isConfigured,
                IsEffective = supported && parentAllowed && isAllowed
            };
        }

        private static AgentAccessLevel DeriveAccessLevel(
            AgentCapabilityDescriptor capability,
            IReadOnlyList<AgentSubAreaPermission> subAreas)
        {
            var anyGranted = false;
            var allSupportedReadsGranted = true;
            var allSupportedWritesGranted = true;
            var anyReadGranted = false;
            var anyWriteGranted = false;

            for (var index = 0; index < capability.SubAreas.Count; index++)
            {
                var descriptor = capability.SubAreas[index];
                var state = subAreas[index];

                if (descriptor.SupportsRead)
                {
                    if (state.CanRead)
                    {
                        anyGranted = true;
                        anyReadGranted = true;
                    }
                    else
                    {
                        allSupportedReadsGranted = false;
                    }
                }

                if (descriptor.SupportsWrite)
                {
                    if (state.CanWrite)
                    {
                        anyGranted = true;
                        anyWriteGranted = true;
                    }
                    else
                    {
                        allSupportedWritesGranted = false;
                    }
                }
            }

            if (!anyGranted)
            {
                return AgentAccessLevel.None;
            }

            if (subAreas.SelectMany(subArea => subArea.Operations)
                .Any(operation => operation.IsSupported && !operation.IsAllowed))
            {
                return AgentAccessLevel.Custom;
            }

            if (allSupportedReadsGranted && allSupportedWritesGranted)
            {
                return AgentAccessLevel.ReadWrite;
            }

            if (allSupportedWritesGranted && !anyReadGranted)
            {
                return AgentAccessLevel.WriteOnly;
            }

            if (allSupportedReadsGranted && !anyWriteGranted)
            {
                return AgentAccessLevel.ReadOnly;
            }

            return AgentAccessLevel.Custom;
        }

        private (
            Dictionary<(string, string), (bool Read, bool Write)> Parents,
            Dictionary<(string, string, string), bool> Operations) Validate(
            SaveAgentPermissionsRequest request,
            AgentRole role)
        {
            var desired = new Dictionary<(string, string), (bool, bool)>();
            var desiredOperations = new Dictionary<(string, string, string), bool>();

            foreach (var capability in request.Capabilities ?? [])
            {
                var descriptor = AgentCapabilityCatalog.FindCapability(capability.Key)
                    ?? throw new AgentPermissionValidationException(
                        $"Unknown capability '{capability.Key}'.");

                foreach (var subArea in capability.SubAreas ?? [])
                {
                    var subDescriptor = descriptor.SubAreas.FirstOrDefault(candidate =>
                        string.Equals(candidate.Key, subArea.Key, StringComparison.Ordinal))
                        ?? throw new AgentPermissionValidationException(
                            $"Unknown sub-area '{subArea.Key}' for capability '{capability.Key}'.");

                    if (subArea.CanRead && !subDescriptor.SupportsRead)
                    {
                        throw new AgentPermissionValidationException(
                            $"Sub-area '{capability.Key}.{subArea.Key}' does not support read access.");
                    }

                    if (subArea.CanRead
                        && !_authorizationPolicy.Allows(
                            role,
                            descriptor.Key,
                            subDescriptor.Key,
                            AgentPermissionKind.Read))
                    {
                        throw new AgentPermissionValidationException(
                            $"Role '{role}' cannot grant AI read access to "
                            + $"'{descriptor.Key}.{subDescriptor.Key}'.");
                    }

                    if (subArea.CanWrite && !subDescriptor.SupportsWrite)
                    {
                        throw new AgentPermissionValidationException(
                            $"Sub-area '{capability.Key}.{subArea.Key}' does not support write access.");
                    }

                    if (subArea.CanWrite
                        && !_authorizationPolicy.Allows(
                            role,
                            descriptor.Key,
                            subDescriptor.Key,
                            AgentPermissionKind.Write))
                    {
                        throw new AgentPermissionValidationException(
                            $"Role '{role}' cannot grant AI write access to "
                            + $"'{descriptor.Key}.{subDescriptor.Key}'.");
                    }

                    desired[(capability.Key, subArea.Key)] = (subArea.CanRead, subArea.CanWrite);

                    foreach (var operation in subArea.Operations ?? [])
                    {
                        var operationDescriptor = subDescriptor.Operations.FirstOrDefault(candidate =>
                            string.Equals(candidate.Key, operation.Key, StringComparison.Ordinal))
                            ?? throw new AgentPermissionValidationException(
                                $"Unknown operation '{operation.Key}' for "
                                + $"'{capability.Key}.{subArea.Key}'.");

                        if (operation.IsAllowed
                            && !_authorizationPolicy.Allows(
                                role,
                                descriptor.Key,
                                subDescriptor.Key,
                                operationDescriptor.Kind))
                        {
                            throw new AgentPermissionValidationException(
                                $"Role '{role}' cannot grant AI {operationDescriptor.Kind.ToString().ToLowerInvariant()} "
                                + $"access to '{descriptor.Key}.{subDescriptor.Key}.{operationDescriptor.Key}'.");
                        }

                        if (!desiredOperations.TryAdd(
                            (capability.Key, subArea.Key, operation.Key),
                            operation.IsAllowed))
                        {
                            throw new AgentPermissionValidationException(
                                $"Operation '{capability.Key}.{subArea.Key}.{operation.Key}' was supplied more than once.");
                        }
                    }
                }
            }

            return (desired, desiredOperations);
        }

        private async Task<HashSet<string>> ReadLegacyDenialsAsync(string ownerUserId, CancellationToken ct)
        {
            var serialized = await _legacySettings.UserSettings.AsNoTracking()
                .Where(row => row.UserId == ownerUserId)
                .Select(row => row.FinancialToolPermissionPreferences)
                .SingleOrDefaultAsync(ct);
            if (serialized is null)
            {
                return new(StringComparer.Ordinal);
            }

            using var json = JsonDocument.Parse(serialized);
            var keys = json.RootElement.ValueKind == JsonValueKind.Array
                ? json.RootElement : json.RootElement.GetProperty("DisabledScopes");
            return (keys.Deserialize<string[]>() ?? []).ToHashSet(StringComparer.Ordinal);
        }

        private async Task<AgentRole> GetRoleAsync(string ownerUserId, CancellationToken ct)
        {
            return await _authDbContext.Users
                .AsNoTracking()
                .Where(user => user.Id == ownerUserId)
                .Select(user => user.EmailVerified ? AgentRole.User : AgentRole.None)
                .SingleOrDefaultAsync(ct);
        }
    }
}
