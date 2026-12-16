using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Chat.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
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
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Support;

internal sealed class TestApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly SqliteConnection _chatConnection = new("Data Source=:memory:");
    private readonly SqliteConnection _settingsConnection = new("Data Source=:memory:");
    private readonly ServiceProvider _sqliteServices =
        new ServiceCollection().AddEntityFrameworkSqlite().BuildServiceProvider();
    private readonly string _dataProtectionPath =
        Path.Combine(Path.GetTempPath(), "zaka-insights-integration-tests", Guid.NewGuid().ToString("N"));

    internal IDocumentGenerationService DocumentGenerationService { get; } =
        Substitute.For<IDocumentGenerationService>();
    internal IDocumentService DocumentService { get; } = Substitute.For<IDocumentService>();
    internal IBudgetDocumentDeliveryService BudgetDocumentDeliveryService { get; } =
        Substitute.For<IBudgetDocumentDeliveryService>();
    internal IFeatureAvailabilityService FeatureAvailabilityService { get; } =
        Substitute.For<IFeatureAvailabilityService>();
    internal IFinancialDataService FinancialDataService { get; } =
        Substitute.For<IFinancialDataService>();
    internal ISalaryService SalaryService { get; } = Substitute.For<ISalaryService>();
    internal IBenefitsService BenefitsService { get; } = Substitute.For<IBenefitsService>();
    internal ISavingsService SavingsService { get; } = Substitute.For<ISavingsService>();
    internal ILoanService LoanService { get; } = Substitute.For<ILoanService>();
    internal IUserSettingsService UserSettingsService { get; } =
        Substitute.For<IUserSettingsService>();
    internal IBudgetDocumentDeliverySettingsService BudgetDocumentDeliverySettingsService { get; } =
        Substitute.For<IBudgetDocumentDeliverySettingsService>();
    internal IPaySlipUploadReminderSettingsService PaySlipUploadReminderSettingsService { get; } =
        Substitute.For<IPaySlipUploadReminderSettingsService>();
    internal ITransactionCategorizationService TransactionCategorizationService { get; } =
        Substitute.For<ITransactionCategorizationService>();
    internal IFinancialInsightsAgent FinancialInsightsAgent { get; } =
        Substitute.For<IFinancialInsightsAgent>();
    internal IChatDictationProvider ChatDictationProvider { get; } = Substitute.For<IChatDictationProvider>();

    internal IChatHistoryService ChatHistoryService { get; } =
        Substitute.For<IChatHistoryService>();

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
            services.RemoveAll<DbContextOptions<ChatDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ChatDbContext>>();
            services.RemoveAll<ChatDbContext>();
            services.RemoveAll<DbContextOptions<SettingsDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<SettingsDbContext>>();
            services.RemoveAll<SettingsDbContext>();
            services.RemoveAll<IVerificationCodeService>();
            services.RemoveAll<IAuthNotificationService>();
            services.RemoveAll<IGoogleTokenValidator>();
            services.RemoveAll<IDataDeletionService>();
            services.RemoveAll<IDataEncryptor>();
            services.RemoveAll<IBudgetService>();
            services.RemoveAll<IDocumentRetentionService>();
            services.RemoveAll<IDocumentGenerationService>();
            services.RemoveAll<IDocumentService>();
            services.RemoveAll<IBudgetDocumentDeliveryService>();
            services.RemoveAll<IFeatureAvailabilityService>();
            services.RemoveAll<IFinancialDataService>();
            services.RemoveAll<ISalaryService>();
            services.RemoveAll<IBenefitsService>();
            services.RemoveAll<ISavingsService>();
            services.RemoveAll<ILoanService>();
            services.RemoveAll<IUserSettingsService>();
            services.RemoveAll<IBudgetDocumentDeliverySettingsService>();
            services.RemoveAll<IPaySlipUploadReminderSettingsService>();
            services.RemoveAll<ITransactionCategorizationService>();
            services.RemoveAll<IFinancialInsightsAgent>();
            services.RemoveAll<IChatHistoryService>();
            services.RemoveAll<IChatDictationProvider>();

            _connection.Open();
            _chatConnection.Open();
            _settingsConnection.Open();
            services.AddDbContext<ChatDbContext>(options => options.UseSqlite(_chatConnection).UseInternalServiceProvider(_sqliteServices));
            services.AddDbContext<SettingsDbContext>(options => options.UseSqlite(_settingsConnection).UseInternalServiceProvider(_sqliteServices));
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
            services.AddSingleton(DocumentGenerationService);
            services.AddSingleton(DocumentService);
            services.AddSingleton(BudgetDocumentDeliveryService);
            services.AddSingleton(FeatureAvailabilityService);
            services.AddSingleton(FinancialDataService);
            services.AddSingleton(SalaryService);
            services.AddSingleton(BenefitsService);
            services.AddSingleton(SavingsService);
            services.AddSingleton(LoanService);
            services.AddSingleton(UserSettingsService);
            services.AddSingleton(BudgetDocumentDeliverySettingsService);
            services.AddSingleton(PaySlipUploadReminderSettingsService);
            services.AddSingleton(TransactionCategorizationService);
            services.AddSingleton(FinancialInsightsAgent);
            services.AddSingleton(ChatHistoryService);
            services.AddSingleton(ChatDictationProvider);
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
        var chat = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        var settings = scope.ServiceProvider.GetRequiredService<SettingsDbContext>();
        await chat.Database.EnsureDeletedAsync();
        await chat.Database.EnsureCreatedAsync();
        await settings.Database.EnsureDeletedAsync();
        await settings.Database.EnsureCreatedAsync();
        Services.GetRequiredService<RecordingBudgetService>().Reset();
        Services.GetRequiredService<RecordingDocumentRetentionService>().Reset();
        DocumentGenerationService.ClearReceivedCalls();
        DocumentService.ClearReceivedCalls();
        BudgetDocumentDeliveryService.ClearReceivedCalls();
        FeatureAvailabilityService.ClearReceivedCalls();
        FinancialDataService.ClearReceivedCalls();
        SalaryService.ClearReceivedCalls();
        BenefitsService.ClearReceivedCalls();
        SavingsService.ClearReceivedCalls();
        LoanService.ClearReceivedCalls();
        UserSettingsService.ClearReceivedCalls();
        BudgetDocumentDeliverySettingsService.ClearReceivedCalls();
        PaySlipUploadReminderSettingsService.ClearReceivedCalls();
        TransactionCategorizationService.ClearReceivedCalls();
        FinancialInsightsAgent.ClearReceivedCalls();
        ChatHistoryService.ClearReceivedCalls();
        ChatDictationProvider.ClearReceivedCalls();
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
        _chatConnection.Dispose();
        _settingsConnection.Dispose();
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
