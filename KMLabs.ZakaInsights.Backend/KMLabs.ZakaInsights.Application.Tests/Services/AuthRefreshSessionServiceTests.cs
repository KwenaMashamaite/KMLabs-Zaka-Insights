using AutoMapper;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DataAccess.Security;
using KMLabs.ZakaInsights.DTOs.Auth;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class AuthRefreshSessionServiceTests
{
    private static readonly DateTime InitialUtc = new(2026, 1, 15, 8, 0, 0, DateTimeKind.Utc);
    private const string FirstAccount = "first-account";
    private const string SecondAccount = "second-account";

    private SqliteConnection _connection = null!;
    private DbContextOptions<AuthDbContext> _dbOptions = null!;
    private MutableClock _clock = null!;
    private IMapper _mapper = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await _connection.OpenAsync();
        _dbOptions = new DbContextOptionsBuilder<AuthDbContext>()
            .UseSqlite(_connection)
            .Options;
        _clock = new MutableClock(InitialUtc);
        _mapper = new MapperConfiguration(cfg => cfg.AddProfile<AuthMappingProfile>(),
            NullLoggerFactory.Instance).CreateMapper();

        await using var db = CreateContext();
        await db.Database.EnsureCreatedAsync();
        db.Users.AddRange(User(FirstAccount), User(SecondAccount));
        await db.SaveChangesAsync();
    }

    [TearDown]
    public async Task TearDown()
    {
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task RotateAsync_WithExpiredBearerAndLiveRefresh_RotatesAndKeepsOnlyDigests()
    {
        var original = await IssueAsync(FirstAccount, "initial-client-bearer");
        _clock.Now = new DateTimeOffset(InitialUtc.AddHours(1));

        MobileAuthTokenResponse updated;
        await using (var db = CreateContext())
        {
            updated = await CreateService(db).RotateAsync(original.RefreshToken, CancellationToken.None);
        }

        await using var persisted = CreateContext();
        var session = await persisted.RefreshSessions.SingleAsync();
        var spent = await persisted.UsedRefreshTokens.SingleAsync();
        var tokens = await persisted.AccessTokens.OrderBy(item => item.Id).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(updated.Profile.Id, Is.EqualTo(FirstAccount));
            Assert.That(updated.RefreshExpiresAt, Is.EqualTo(original.RefreshExpiresAt));
            Assert.That(updated.ExpiresAt, Is.EqualTo(_clock.Now.UtcDateTime.AddMinutes(2)));
            Assert.That(updated.AccessToken, Is.Not.EqualTo(original.AccessToken));
            Assert.That(updated.RefreshToken, Is.Not.EqualTo(original.RefreshToken));
            Assert.That(session.TokenHash, Is.EqualTo(TokenHasher.Hash(updated.RefreshToken)));
            Assert.That(session.TokenHash, Is.Not.EqualTo(updated.RefreshToken));
            Assert.That(spent.TokenHash, Is.EqualTo(TokenHasher.Hash(original.RefreshToken)));
            Assert.That(spent.SessionId, Is.EqualTo(session.Id));
            Assert.That(tokens[0].RevokedAt, Is.EqualTo(_clock.Now.UtcDateTime));
            Assert.That(tokens[1].TokenHash, Is.EqualTo(TokenHasher.Hash(updated.AccessToken)));
            Assert.That(tokens[1].RefreshSessionId, Is.EqualTo(session.Id));
            Assert.That(tokens[1].ExpiresAt - tokens[1].CreatedAt, Is.EqualTo(TimeSpan.FromMinutes(2)));
        });
    }

    [Test]
    public async Task RotateAsync_WhenRetiredTokenIsReplayed_RevokesOnlyOwningSession()
    {
        var original = await IssueAsync(FirstAccount, "first-account-bearer");
        var other = await IssueAsync(SecondAccount, "second-account-bearer");
        await using (var rotate = CreateContext())
        {
            await CreateService(rotate).RotateAsync(original.RefreshToken, CancellationToken.None);
        }

        await using (var replay = CreateContext())
        {
            var failure = Assert.ThrowsAsync<AuthUnauthorizedException>(
                () => CreateService(replay).RotateAsync(original.RefreshToken, CancellationToken.None));
            Assert.That(failure!.Message, Is.EqualTo("Your session has ended. Please sign in again."));
        }

        await using var persisted = CreateContext();
        var remaining = await persisted.RefreshSessions.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(remaining.UserId, Is.EqualTo(SecondAccount));
            Assert.That(remaining.TokenHash, Is.EqualTo(TokenHasher.Hash(other.RefreshToken)));
        });
        Assert.That(await persisted.AccessTokens.CountAsync(item => item.UserId == FirstAccount), Is.Zero);
        Assert.That(await persisted.AccessTokens.CountAsync(item => item.UserId == SecondAccount), Is.EqualTo(1));
        Assert.That(await persisted.UsedRefreshTokens.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task RevokeAsync_WithRetiredCredential_EndsReplacementSessionAndIsIdempotent()
    {
        var original = await IssueAsync(FirstAccount, "signed-out-bearer");
        await using (var rotate = CreateContext())
        {
            await CreateService(rotate).RotateAsync(original.RefreshToken, CancellationToken.None);
        }

        await using (var signOut = CreateContext())
        {
            var service = CreateService(signOut);
            await service.RevokeAsync(original.RefreshToken, CancellationToken.None);
            await service.RevokeAsync(original.RefreshToken, CancellationToken.None);
        }

        await using var persisted = CreateContext();
        Assert.That(await persisted.RefreshSessions.AnyAsync(), Is.False);
        Assert.That(await persisted.AccessTokens.AnyAsync(), Is.False);
        Assert.That(await persisted.UsedRefreshTokens.AnyAsync(), Is.False);
    }

    [Test]
    public async Task RotateAsync_WhenAbsoluteExpiryIsReached_RejectsAndCleansUp()
    {
        var original = await IssueAsync(FirstAccount, "expiring-bearer");
        _clock.Now = new DateTimeOffset(original.RefreshExpiresAt);
        await using (var rotate = CreateContext())
        {
            Assert.ThrowsAsync<AuthUnauthorizedException>(
                () => CreateService(rotate).RotateAsync(original.RefreshToken, CancellationToken.None));
        }

        await using var persisted = CreateContext();
        Assert.That(await persisted.RefreshSessions.AnyAsync(), Is.False);
        Assert.That(await persisted.AccessTokens.AnyAsync(), Is.False);
    }

    [Test]
    public async Task StartAsync_WhenPreviousFamilyExpired_PrunesItAndKeepsLegacyBearer()
    {
        var original = await IssueAsync(FirstAccount, "expiring-bearer");
        await using (var rotate = CreateContext())
        {
            await CreateService(rotate).RotateAsync(original.RefreshToken, CancellationToken.None);
        }
        _clock.Now = new DateTimeOffset(original.RefreshExpiresAt);
        await using (var legacy = CreateContext())
        {
            legacy.AccessTokens.Add(new AuthAccessToken
            {
                UserId = FirstAccount, TokenHash = TokenHasher.Hash("legacy-bearer"),
                CreatedAt = _clock.Now.UtcDateTime, ExpiresAt = _clock.Now.UtcDateTime.AddHours(1)
            });
            await legacy.SaveChangesAsync();
        }

        var other = await IssueAsync(SecondAccount, "fresh-bearer");
        await using var persisted = CreateContext();
        Assert.That(await persisted.RefreshSessions.Select(item => item.TokenHash).SingleAsync(),
            Is.EqualTo(TokenHasher.Hash(other.RefreshToken)));
        Assert.That(await persisted.AccessTokens.CountAsync(item => item.UserId == FirstAccount && item.RefreshSessionId == null),
            Is.EqualTo(1));
        Assert.That(await persisted.UsedRefreshTokens.AnyAsync(), Is.False);
    }

    [Test]
    public async Task StartAsync_WithExpiredLegacyBearer_DoesNotCreateRefreshSession()
    {
        await using var db = CreateContext();
        var expired = InitialUtc.AddMinutes(-1);
        db.AccessTokens.Add(new AuthAccessToken
        {
            UserId = FirstAccount, TokenHash = TokenHasher.Hash("expired-legacy"),
            CreatedAt = expired.AddMinutes(-10), ExpiresAt = expired
        });
        await db.SaveChangesAsync();

        Assert.ThrowsAsync<AuthUnauthorizedException>(
            () => CreateService(db).StartAsync(
                new AuthTokenResponse("expired-legacy", expired, Profile(FirstAccount)), CancellationToken.None));
        Assert.That(await db.RefreshSessions.AnyAsync(), Is.False);
    }

    [Test]
    public async Task RotateAsync_NearRefreshExpiry_DoesNotExtendAccessPastTheSession()
    {
        var original = await IssueAsync(FirstAccount, "expiring-session-bearer");
        _clock.Now = new DateTimeOffset(original.RefreshExpiresAt.AddSeconds(-30));

        await using var db = CreateContext();
        var rotated = await CreateService(db).RotateAsync(original.RefreshToken, CancellationToken.None);

        var persisted = await db.AccessTokens.SingleAsync(item => item.RevokedAt == null);
        Assert.Multiple(() =>
        {
            Assert.That(rotated.ExpiresAt, Is.EqualTo(original.RefreshExpiresAt));
            Assert.That(persisted.ExpiresAt, Is.EqualTo(rotated.ExpiresAt));
        });
    }

    private async Task<MobileAuthTokenResponse> IssueAsync(string userId, string bearer)
    {
        await using var db = CreateContext();
        var now = _clock.Now.UtcDateTime;
        var expiry = now.AddMinutes(2);
        db.AccessTokens.Add(new AuthAccessToken
        {
            UserId = userId, TokenHash = TokenHasher.Hash(bearer), CreatedAt = now, ExpiresAt = expiry
        });
        await db.SaveChangesAsync();

        return await CreateService(db).StartAsync(new AuthTokenResponse(bearer, expiry, Profile(userId)), CancellationToken.None);
    }

    private AuthDbContext CreateContext() => new(_dbOptions, new AesGcmDataEncryptor(new DataEncryptionOptions()));

    private AuthRefreshSessionService CreateService(AuthDbContext db) =>
        new(db, _mapper, _clock);

    private static AuthProfile Profile(string userId) => new(userId, "Test", "Account", userId + "@example.com", true);

    private static AuthUser User(string userId) => new()
    {
        Id = userId, Name = "Test", Surname = "Account",
        Email = userId + "@example.com", NormalizedEmail = userId.ToUpperInvariant() + "@EXAMPLE.COM",
        EmailVerified = true, CreatedAt = InitialUtc, UpdatedAt = InitialUtc
    };

    private sealed class MutableClock(DateTime initial) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(initial);
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
