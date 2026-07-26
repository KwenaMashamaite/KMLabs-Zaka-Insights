using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DTOs.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Support;

internal sealed class TestApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _sqliteServices =
        new ServiceCollection().AddEntityFrameworkSqlite().BuildServiceProvider();
    private readonly string _dataProtectionPath =
        Path.Combine(Path.GetTempPath(), "zaka-insights-integration-tests", Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=unused;Database=unused;Username=unused;Password=unused",
                ["DataProtection:KeyPath"] = _dataProtectionPath,
                ["Authentication:AccessTokenMinutes"] = "30",
                ["Authentication:VerificationCodeMinutes"] = "10",
                ["Authentication:VerificationCodeLength"] = "6",
                ["Authentication:PasswordResetCodeMinutes"] = "15",
                ["Authentication:OtpVerificationEnabled"] = "true",
                ["DataEncryption:Enabled"] = "false"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<DbContextOptions<AuthDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AuthDbContext>>();
            services.RemoveAll<AuthDbContext>();
            services.RemoveAll<IVerificationCodeService>();
            services.RemoveAll<IAuthNotificationService>();
            services.RemoveAll<IGoogleTokenValidator>();
            services.RemoveAll<IDataDeletionService>();
            services.RemoveAll<IDataEncryptor>();
            services.RemoveAll<IBudgetService>();
            services.RemoveAll<IDocumentRetentionService>();

            _connection.Open();
            services.AddSingleton(_connection);
            services.AddDbContext<AuthDbContext>((provider, options) =>
                options
                    .UseSqlite(provider.GetRequiredService<SqliteConnection>())
                    .UseInternalServiceProvider(_sqliteServices));

            services.AddSingleton<IVerificationCodeService, DeterministicVerificationCodeService>();
            services.AddSingleton<IAuthNotificationService, RecordingAuthNotificationService>();
            services.AddSingleton<IGoogleTokenValidator, StubGoogleTokenValidator>();
            services.AddScoped<IDataDeletionService, AuthDatabaseDeletionService>();
            services.AddSingleton<IDataEncryptor, PlaintextTestDataEncryptor>();
            services.AddSingleton<RecordingBudgetService>();
            services.AddSingleton<IBudgetService>(
                provider => provider.GetRequiredService<RecordingBudgetService>());
            services.AddSingleton<RecordingDocumentRetentionService>();
            services.AddSingleton<IDocumentRetentionService>(
                provider => provider.GetRequiredService<RecordingDocumentRetentionService>());
            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.AccessTokenMinutes = 30;
                options.VerificationCodeMinutes = 10;
                options.VerificationCodeLength = 6;
                options.PasswordResetCodeMinutes = 15;
                options.OtpVerificationEnabled = true;
            });
        });
    }

    internal async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        await database.Database.EnsureDeletedAsync();
        await database.Database.EnsureCreatedAsync();
        Services.GetRequiredService<RecordingBudgetService>().Reset();
        Services.GetRequiredService<RecordingDocumentRetentionService>().Reset();
    }

    internal TService GetTestService<TService>()
        where TService : notnull =>
        Services.GetRequiredService<TService>();

    internal async Task<TResult> QueryDatabaseAsync<TResult>(
        Func<AuthDbContext, Task<TResult>> query)
    {
        using var scope = Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        return await query(database);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        _connection.Dispose();
        _sqliteServices.Dispose();
        if (Directory.Exists(_dataProtectionPath))
        {
            Directory.Delete(_dataProtectionPath, recursive: true);
        }
    }
}

internal sealed class DeterministicVerificationCodeService : IVerificationCodeService
{
    internal const string Code = "123456";

    public string CreateCode() => Code;

    public string Hash(string code) => $"test-hash:{code}";

    public bool Verify(string code, string hash) =>
        string.Equals(Hash(code), hash, StringComparison.Ordinal);
}

internal sealed class RecordingAuthNotificationService : IAuthNotificationService
{
    public Task SendEmailVerificationAsync(
        string email,
        string name,
        string code,
        CancellationToken ct = default) => Task.CompletedTask;

    public Task SendSignInOtpAsync(
        string email,
        string name,
        string code,
        int expiresInMinutes,
        CancellationToken ct = default) => Task.CompletedTask;

    public Task SendPasswordResetOtpAsync(
        string email,
        string name,
        string code,
        int expiresInMinutes,
        CancellationToken ct = default) => Task.CompletedTask;

    public Task SendPasswordResetConfirmationAsync(
        string email,
        string name,
        CancellationToken ct = default) => Task.CompletedTask;

    public Task SendDocumentPasswordResetOtpAsync(
        string email,
        string name,
        string code,
        int expiresInMinutes,
        CancellationToken ct = default) => Task.CompletedTask;
}

internal sealed class StubGoogleTokenValidator : IGoogleTokenValidator
{
    public Task<GoogleAuthProfile?> ValidateAsync(
        string idToken,
        CancellationToken ct = default)
    {
        GoogleAuthProfile? profile = idToken == "valid-google-token"
            ? new GoogleAuthProfile(
                "google-subject-123",
                "google.user@example.com",
                "Google",
                "User")
            : null;

        return Task.FromResult(profile);
    }
}

internal sealed class AuthDatabaseDeletionService(AuthDbContext database) : IDataDeletionService
{
    public async Task DeleteUserDataAsync(string userId, CancellationToken ct = default)
    {
        var user = await database.Users.SingleAsync(item => item.Id == userId, ct);
        database.Users.Remove(user);
        await database.SaveChangesAsync(ct);
    }
}

internal sealed class PlaintextTestDataEncryptor : IDataEncryptor
{
    public string? Protect(string? plaintext, string purpose) => plaintext;

    public string? Unprotect(string? storedValue, string purpose) => storedValue;

    public string CreateLookup(string normalizedValue, string purpose) => normalizedValue;

    public IReadOnlyCollection<string> CreateLookupCandidates(string normalizedValue, string purpose) =>
        [normalizedValue];
}
