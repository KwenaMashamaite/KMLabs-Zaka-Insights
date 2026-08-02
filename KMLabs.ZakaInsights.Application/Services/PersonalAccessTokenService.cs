using System.Security.Cryptography;
using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models.Auth;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DTOs.Auth;
using Microsoft.EntityFrameworkCore;
using PersonalAccessTokenEntity = KMLabs.ZakaInsights.DataAccess.Auth.Entities.PersonalAccessToken;

namespace KMLabs.ZakaInsights.Application.Services;

/// <inheritdoc />
public sealed class PersonalAccessTokenService : IPersonalAccessTokenService
{
    private readonly AuthDbContext _db;
    private readonly IMapper _mapper;

    /// <summary>
    /// Creates a personal access token service.
    /// </summary>
    /// <param name="db">The authentication data context.</param>
    /// <param name="mapper">The object mapper.</param>
    public PersonalAccessTokenService(
        AuthDbContext db,
        IMapper mapper)
    {
        _db = db;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PersonalAccessToken>> GetAllAsync(
        string userId,
        CancellationToken ct = default)
    {
        var tokens = await _db.PersonalAccessTokens
            .AsNoTracking()
            .Where(token => token.UserId == userId)
            .OrderByDescending(token => token.CreatedAt)
            .ToListAsync(ct);

        return _mapper.Map<IReadOnlyList<PersonalAccessToken>>(tokens);
    }

    /// <inheritdoc />
    public async Task<PersonalAccessToken> GetAsync(
        string userId,
        int id,
        CancellationToken ct = default)
    {
        var token = await FindOwnedAsync(userId, id, ct);

        return _mapper.Map<PersonalAccessToken>(token);
    }

    /// <inheritdoc />
    public async Task<IssuedPersonalAccessToken> CreateAsync(
        string userId,
        CreatePersonalAccessTokenRequest request,
        CancellationToken ct = default)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length is < 2 or > 100)
        {
            throw new InvalidOperationException("Token name must be between 2 and 100 characters.");
        }

        if (!HasPermission(request))
        {
            throw new InvalidOperationException("Select at least one budget permission.");
        }

        if (request.ExpiresAt.HasValue && request.ExpiresAt.Value <= DateTime.UtcNow)
        {
            throw new InvalidOperationException("Token expiry must be in the future.");
        }

        var secret = CreateSecret();
        var token = new PersonalAccessTokenEntity
        {
            UserId = userId,
            Name = name,
            TokenHash = TokenHasher.Hash(secret),
            TokenPrefix = CreateDisplayPrefix(secret),
            CanReadBudgets = request.CanReadBudgets,
            CanWriteBudgets = request.CanWriteBudgets,
            CanReadBudgetProposal = request.CanReadBudgetProposal,
            CanReadBudgetItems = request.CanReadBudgetItems,
            CanWriteBudgetItems = request.CanWriteBudgetItems,
            CanReadBudgetItemTransactions = request.CanReadBudgetItemTransactions,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = request.ExpiresAt?.ToUniversalTime()
        };

        _db.PersonalAccessTokens.Add(token);
        await _db.SaveChangesAsync(ct);

        var tokenDto = _mapper.Map<PersonalAccessToken>(token);
        return new IssuedPersonalAccessToken(tokenDto, secret);
    }

    /// <inheritdoc />
    public async Task<IssuedPersonalAccessToken> RotateAsync(
        string userId,
        int id,
        CancellationToken ct = default)
    {
        var token = await FindOwnedAsync(userId, id, ct);
        var secret = CreateSecret();
        var now = DateTime.UtcNow;
        var lifetime = token.ExpiresAt.HasValue
            ? token.ExpiresAt.Value - token.CreatedAt
            : (TimeSpan?)null;

        token.TokenHash = TokenHasher.Hash(secret);
        token.TokenPrefix = CreateDisplayPrefix(secret);
        token.CreatedAt = now;
        token.LastUsedAt = null;
        token.RevokedAt = null;
        token.ExpiresAt = lifetime.HasValue
            ? now.Add(lifetime.Value)
            : null;

        await _db.SaveChangesAsync(ct);

        var tokenDto = _mapper.Map<PersonalAccessToken>(token);
        return new IssuedPersonalAccessToken(tokenDto, secret);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(
        string userId,
        int id,
        CancellationToken ct = default)
    {
        var token = await FindOwnedAsync(userId, id, ct);

        _db.PersonalAccessTokens.Remove(token);
        await _db.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task<ValidatedPersonalAccessToken?> ValidateAsync(
        string secret,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(secret) ||
            !secret.StartsWith(
                PersonalAccessTokenDefaults.SecretPrefix,
                StringComparison.Ordinal))
        {
            return null;
        }

        var now = DateTime.UtcNow;
        var hash = TokenHasher.Hash(secret);
        var token = await _db.PersonalAccessTokens.FirstOrDefaultAsync(
            item => item.TokenHash == hash &&
                item.RevokedAt == null &&
                (!item.ExpiresAt.HasValue || item.ExpiresAt > now),
            ct);

        if (token is null)
        {
            return null;
        }

        token.LastUsedAt = now;
        await _db.SaveChangesAsync(ct);

        return _mapper.Map<ValidatedPersonalAccessToken>(token);
    }

    /// <inheritdoc />
    public async Task<PersonalAccessTokenValidationResult> ValidateRequirementsAsync(
        string secret,
        IReadOnlyCollection<PersonalAccessTokenPermission> requiredPermissions,
        CancellationToken ct = default)
    {
        var normalizedPermissions = NormalizeRequiredPermissions(requiredPermissions);
        if (normalizedPermissions.Count == 0)
        {
            throw new InvalidOperationException(
                "Specify at least one required budget permission.");
        }

        var unsupportedPermissions = normalizedPermissions
            .Where(permission => !Enum.IsDefined(permission))
            .ToList();
        if (unsupportedPermissions.Count > 0)
        {
            var unsupportedPermissionNames = string.Join(
                ", ",
                unsupportedPermissions);

            throw new InvalidOperationException(
                $"Unsupported personal access token permission: {unsupportedPermissionNames}.");
        }

        var token = await ValidateAsync(secret, ct);
        var missingPermissions = GetMissingPermissions(
            token,
            normalizedPermissions);
        var isValid = token is not null;
        var hasRequiredPermissions = isValid && missingPermissions.Count == 0;

        return new PersonalAccessTokenValidationResult(
            isValid,
            hasRequiredPermissions,
            token?.UserId,
            token?.CanReadBudgets == true,
            token?.CanWriteBudgets == true,
            token?.CanReadBudgetProposal == true,
            token?.CanReadBudgetItems == true,
            token?.CanWriteBudgetItems == true,
            token?.CanReadBudgetItemTransactions == true,
            missingPermissions);
    }

    private async Task<PersonalAccessTokenEntity> FindOwnedAsync(
        string userId,
        int id,
        CancellationToken ct)
    {
        var token = await _db.PersonalAccessTokens.FirstOrDefaultAsync(
            item => item.Id == id && item.UserId == userId,
            ct);

        if (token is null)
        {
            throw new InvalidOperationException("The access token could not be found.");
        }

        return token;
    }

    private static bool HasPermission(CreatePersonalAccessTokenRequest request)
    {
        return request.CanReadBudgets ||
            request.CanWriteBudgets ||
            request.CanReadBudgetProposal ||
            request.CanReadBudgetItems ||
            request.CanWriteBudgetItems ||
            request.CanReadBudgetItemTransactions;
    }

    private static IReadOnlyList<PersonalAccessTokenPermission> NormalizeRequiredPermissions(
        IReadOnlyCollection<PersonalAccessTokenPermission>? requiredPermissions)
    {
        if (requiredPermissions is null)
        {
            return [];
        }

        return requiredPermissions
            .Distinct()
            .ToList();
    }

    private static IReadOnlyList<PersonalAccessTokenPermission> GetMissingPermissions(
        ValidatedPersonalAccessToken? token,
        IReadOnlyList<PersonalAccessTokenPermission> requiredPermissions)
    {
        var missingPermissions = new List<PersonalAccessTokenPermission>();

        foreach (var requiredPermission in requiredPermissions)
        {
            if (!HasPermission(token, requiredPermission))
            {
                missingPermissions.Add(requiredPermission);
            }
        }

        return missingPermissions;
    }

    private static bool HasPermission(
        ValidatedPersonalAccessToken? token,
        PersonalAccessTokenPermission permission)
    {
        if (token is null)
        {
            return false;
        }

        switch (permission)
        {
            case PersonalAccessTokenPermission.BudgetsRead:
                return token.CanReadBudgets;
            case PersonalAccessTokenPermission.BudgetsWrite:
                return token.CanWriteBudgets;
            case PersonalAccessTokenPermission.BudgetProposalRead:
                return token.CanReadBudgetProposal;
            case PersonalAccessTokenPermission.BudgetItemsRead:
                return token.CanReadBudgetItems;
            case PersonalAccessTokenPermission.BudgetItemsWrite:
                return token.CanWriteBudgetItems;
            case PersonalAccessTokenPermission.BudgetItemTransactionsRead:
                return token.CanReadBudgetItemTransactions;
            default:
                return false;
        }
    }

    private static string CreateSecret()
    {
        var secretBytes = RandomNumberGenerator.GetBytes(32);
        var encodedSecret = Convert.ToBase64String(secretBytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        return PersonalAccessTokenDefaults.SecretPrefix + encodedSecret;
    }

    private static string CreateDisplayPrefix(string secret)
    {
        var prefixLength = Math.Min(17, secret.Length);
        return $"{secret[..prefixLength]}...{secret[^4..]}";
    }
}
