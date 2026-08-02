using AutoMapper;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Models.Auth;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DTOs.Auth;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class PersonalAccessTokenServiceTests
{
    private const string UserId = "pat-test-user";
    private SqliteConnection _connection = null!;
    private AuthDbContext _db = null!;
    private PersonalAccessTokenService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _db = new AuthDbContext(
            new DbContextOptionsBuilder<AuthDbContext>().UseSqlite(_connection).Options,
            new TestDataEncryptor());
        await _db.Database.EnsureCreatedAsync();
        _db.Users.Add(new AuthUser
        {
            Id = UserId,
            Name = "Pat",
            Surname = "Tester",
            Email = "pat@example.com",
            NormalizedEmail = "PAT@EXAMPLE.COM",
            EmailVerified = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        var mapperConfiguration = new MapperConfiguration(
            configuration => configuration.AddProfile<AuthMappingProfile>(),
            NullLoggerFactory.Instance);

        _service = new PersonalAccessTokenService(
            _db,
            mapperConfiguration.CreateMapper());
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task CreateAsync_WithGranularPermissions_StoresHashAndReturnsSecretOnce()
    {
        var result = await _service.CreateAsync(UserId, Request());
        var stored = await _db.PersonalAccessTokens.SingleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.Secret, Does.StartWith(PersonalAccessTokenDefaults.SecretPrefix));
            Assert.That(stored.TokenHash, Is.Not.EqualTo(result.Secret));
            Assert.That(stored.TokenPrefix, Is.EqualTo(result.Token.TokenPrefix));
            Assert.That(stored.CanReadBudgets, Is.True);
            Assert.That(stored.CanWriteBudgets, Is.False);
            Assert.That(stored.CanReadBudgetProposal, Is.False);
            Assert.That(stored.CanReadBudgetItems, Is.True);
            Assert.That(stored.CanWriteBudgetItems, Is.True);
            Assert.That(stored.CanReadBudgetItemTransactions, Is.False);
        });
    }

    [Test]
    public async Task ValidateAsync_WithIssuedToken_ReturnsOnlyGrantedPermissionsAndTracksUse()
    {
        var issued = await _service.CreateAsync(UserId, Request());

        var result = await _service.ValidateAsync(issued.Secret);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.UserId, Is.EqualTo(UserId));
            Assert.That(result.CanReadBudgets, Is.True);
            Assert.That(result.CanReadBudgetProposal, Is.False);
            Assert.That(result.CanReadBudgetItems, Is.True);
            Assert.That(result.CanWriteBudgetItems, Is.True);
            Assert.That(result.CanReadBudgetItemTransactions, Is.False);
            Assert.That(_db.PersonalAccessTokens.Single().LastUsedAt, Is.Not.Null);
        });
    }

    [Test]
    public async Task RotateAsync_ReplacesSecretAndInvalidatesPreviousSecret()
    {
        var original = await _service.CreateAsync(UserId, Request());
        var replacement = await _service.RotateAsync(UserId, original.Token.Id);

        Assert.Multiple(() =>
        {
            Assert.That(replacement.Secret, Is.Not.EqualTo(original.Secret));
            Assert.That(replacement.Token.CanReadBudgetItems, Is.True);
            Assert.That(replacement.Token.CanWriteBudgetItems, Is.True);
        });
        Assert.That(await _service.ValidateAsync(original.Secret), Is.Null);
        Assert.That(await _service.ValidateAsync(replacement.Secret), Is.Not.Null);
    }

    [Test]
    public async Task ValidateAsync_WhenExpired_ReturnsNullWithoutUpdatingLastUsed()
    {
        var issued = await _service.CreateAsync(UserId, Request(DateTime.UtcNow.AddDays(1)));
        var stored = await _db.PersonalAccessTokens.SingleAsync();
        stored.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        await _db.SaveChangesAsync();

        Assert.That(await _service.ValidateAsync(issued.Secret), Is.Null);
        Assert.That(stored.LastUsedAt, Is.Null);
    }

    [Test]
    public async Task DeleteAsync_WithOwnedToken_RemovesCredential()
    {
        var issued = await _service.CreateAsync(UserId, Request());

        await _service.DeleteAsync(UserId, issued.Token.Id);

        Assert.That(await _db.PersonalAccessTokens.CountAsync(), Is.Zero);
        Assert.That(await _service.ValidateAsync(issued.Secret), Is.Null);
    }

    private static CreatePersonalAccessTokenRequest Request(DateTime? expiresAt = null) => new(
        "Budget integration", true, false, false, true, true, false,
        expiresAt ?? DateTime.UtcNow.AddDays(30));
}
