using System.Security.Cryptography;
using AutoMapper;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DTOs.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <summary>Issues and rotates independently expiring native refresh credentials.</summary>
    public sealed class AuthRefreshSessionService : IAuthRefreshSessionService
    {
        private const string ExpiredSessionMessage = "Your session has ended. Please sign in again.";
        private static readonly TimeSpan RefreshLifetime = TimeSpan.FromDays(7);

        private readonly AuthDbContext _db;
        private readonly IMapper _mapper;
        private readonly AuthenticationOptions _options;
        private readonly TimeProvider _clock;

        /// <summary>Creates a refresh-session service for the active request.</summary>
        /// <param name="db">The authentication database.</param>
        /// <param name="mapper">The account profile mapper.</param>
        /// <param name="options">The access-token settings shared with legacy auth.</param>
        /// <param name="clock">The UTC time provider.</param>
        public AuthRefreshSessionService(AuthDbContext db, IMapper mapper,
            IOptions<AuthenticationOptions> options, TimeProvider clock)
        {
            _db = db;
            _mapper = mapper;
            _options = options.Value;
            _clock = clock;
        }

        /// <inheritdoc />
        public async Task<MobileAuthTokenResponse> StartAsync(AuthTokenResponse token, CancellationToken ct)
        {
            var now = _clock.GetUtcNow().UtcDateTime;
            var digest = TokenHasher.Hash(token.AccessToken);
            var access = await _db.AccessTokens
                .SingleOrDefaultAsync(item => item.TokenHash == digest && item.UserId == token.Profile.Id &&
                    item.RevokedAt == null && item.ExpiresAt > now && item.RefreshSessionId == null, ct)
                ?? throw new AuthUnauthorizedException(ExpiredSessionMessage);

            await _db.RefreshSessions
                .Where(item => item.ExpiresAt <= now)
                .ExecuteDeleteAsync(ct);

            var refreshToken = CreateRefreshToken();
            var session = new AuthRefreshSession
            {
                Id = Guid.NewGuid(),
                UserId = access.UserId,
                TokenHash = TokenHasher.Hash(refreshToken),
                ExpiresAt = now.Add(RefreshLifetime)
            };
            if (access.ExpiresAt > session.ExpiresAt)
            {
                access.ExpiresAt = session.ExpiresAt;
            }

            access.RefreshSessionId = session.Id;
            _db.RefreshSessions.Add(session);

            await _db.SaveChangesAsync(ct);

            return new MobileAuthTokenResponse(token.AccessToken, access.ExpiresAt,
                token.Profile, refreshToken, session.ExpiresAt);
        }

        /// <inheritdoc />
        public async Task<MobileAuthTokenResponse> RotateAsync(string? refreshToken, CancellationToken ct)
        {
            if (refreshToken is not { Length: 64 })
            {
                throw new AuthUnauthorizedException(ExpiredSessionMessage);
            }

            var digest = TokenHasher.Hash(refreshToken);
            var session = await _db.RefreshSessions
                .Include(item => item.User)
                .SingleOrDefaultAsync(item => item.TokenHash == digest, ct);
            if (session is null)
            {
                await RevokeByHashAsync(digest, ct);
                throw new AuthUnauthorizedException(ExpiredSessionMessage);
            }

            var now = _clock.GetUtcNow().UtcDateTime;
            var active = await _db.AccessTokens
                .Where(item => item.RefreshSessionId == session.Id && item.RevokedAt == null)
                .SingleOrDefaultAsync(ct);
            if (session.ExpiresAt <= now || !session.User.EmailVerified || active is null)
            {
                await RevokeSessionAsync(session.Id, ct);
                throw new AuthUnauthorizedException(ExpiredSessionMessage);
            }

            var replacement = CreateRefreshToken();
            var access = Convert.ToHexString(RandomNumberGenerator.GetBytes(64));
            var accessExpiry = now.AddMinutes(_options.AccessTokenMinutes);
            if (accessExpiry > session.ExpiresAt)
            {
                accessExpiry = session.ExpiresAt;
            }

            var response = new MobileAuthTokenResponse(access, accessExpiry,
                _mapper.Map<AuthProfile>(session.User), replacement, session.ExpiresAt);

            active.RevokedAt = now;
            session.TokenHash = TokenHasher.Hash(replacement);
            _db.UsedRefreshTokens.Add(new AuthUsedRefreshToken { SessionId = session.Id, TokenHash = digest });
            _db.AccessTokens.Add(new AuthAccessToken
            {
                UserId = session.UserId,
                RefreshSessionId = session.Id,
                TokenHash = TokenHasher.Hash(access),
                CreatedAt = now,
                ExpiresAt = accessExpiry
            });

            try
            {
                // Save the digest change, spent credential and replacement bearer in one transaction.
                // The optimistic digest condition works across all API instances.
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                await RevokeSessionAsync(session.Id, ct);
                throw new AuthUnauthorizedException(ExpiredSessionMessage);
            }
            catch (DbUpdateException)
            {
                if (!await _db.UsedRefreshTokens.AnyAsync(item => item.TokenHash == digest, ct)
                    && await _db.RefreshSessions.AnyAsync(item => item.Id == session.Id, ct))
                {
                    throw;
                }

                await RevokeSessionAsync(session.Id, ct);
                throw new AuthUnauthorizedException(ExpiredSessionMessage);
            }

            return response;
        }

        /// <inheritdoc />
        public Task RevokeAsync(string? refreshToken, CancellationToken ct)
        {
            return refreshToken is { Length: 64 }
                ? RevokeByHashAsync(TokenHasher.Hash(refreshToken), ct)
                : Task.CompletedTask;
        }

        private async Task RevokeByHashAsync(string digest, CancellationToken ct)
        {
            var sessionId = await _db.RefreshSessions
                .Where(item => item.TokenHash == digest)
                .Select(item => (Guid?)item.Id)
                .SingleOrDefaultAsync(ct);
            sessionId ??= await _db.UsedRefreshTokens
                .Where(item => item.TokenHash == digest)
                .Select(item => (Guid?)item.SessionId)
                .SingleOrDefaultAsync(ct);
            if (sessionId.HasValue)
            {
                await RevokeSessionAsync(sessionId.Value, ct);
            }
        }

        private Task<int> RevokeSessionAsync(Guid sessionId, CancellationToken ct)
        {
            return _db.RefreshSessions
                .Where(item => item.Id == sessionId)
                .ExecuteDeleteAsync(ct);
        }

        private static string CreateRefreshToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    }
}
