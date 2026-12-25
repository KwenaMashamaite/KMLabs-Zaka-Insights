using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Context;
using KMLabs.ZakaInsights.DataAccess.Budgets.Context;
using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
using KMLabs.ZakaInsights.DataAccess.DataProtection.Context;
using KMLabs.ZakaInsights.DataAccess.Documents.Context;
using KMLabs.ZakaInsights.DataAccess.Loans.CreditCards.Context;
using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Context;
using KMLabs.ZakaInsights.DataAccess.Salary.Context;
using KMLabs.ZakaInsights.DataAccess.Savings.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using KMLabs.ZakaInsights.DataAccess.Transfers.Context;
using KMLabs.ZakaInsights.DataAccess.Transfers.Seeding;
using KMLabs.ZakaInsights.DataAccess.Chat.Context;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Provides data access dependency registration.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds data access services.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddDataAccess(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        var encryptionSection = configuration.GetSection(DataEncryptionOptions.SectionName);
        var encryptionOptions = new DataEncryptionOptions
        {
            Enabled = bool.TryParse(encryptionSection[nameof(DataEncryptionOptions.Enabled)], out var enabled) && enabled,
            ActiveKeyId = encryptionSection[nameof(DataEncryptionOptions.ActiveKeyId)] ?? string.Empty,
            Keys = encryptionSection.GetSection(nameof(DataEncryptionOptions.Keys))
                .GetChildren()
                .Where(child => child.Value is not null)
                .ToDictionary(child => child.Key, child => child.Value!, StringComparer.Ordinal)
        };
        services.AddSingleton(encryptionOptions);
        services.AddSingleton<IDataEncryptor, AesGcmDataEncryptor>();
        services.AddScoped<IDataEncryptionMigrationService, DataEncryptionMigrationService>();

        // DbContexts
        services.AddDbContext<CapitecBankDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                b.MigrationsHistoryTable("__EFMigrationsHistory", "capitec"));
        });

        services.AddDbContext<DiscoveryBankDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                b.MigrationsHistoryTable("__EFMigrationsHistory", "discovery"));
        });

        services.AddDbContext<AuthDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                b.MigrationsHistoryTable("__EFMigrationsHistory", "auth"));
        });

        services.AddDbContext<SettingsDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                b.MigrationsHistoryTable("__EFMigrationsHistory", "settings"));
        });

        services.AddDbContext<ChatDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                b.MigrationsHistoryTable("__EFMigrationsHistory", "chat"));
        });

        services.AddDbContext<SavingsDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                b.MigrationsHistoryTable("__EFMigrationsHistory", "savings"));
        });

        services.AddDbContext<BudgetsDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                b.MigrationsHistoryTable("__EFMigrationsHistory", "budgets"));
        });

        services.AddDbContext<StandardBankPetrolCardDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                b.MigrationsHistoryTable("__EFMigrationsHistory", "benefits"));
        });

        services.AddDbContext<CategorizationDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                b.MigrationsHistoryTable("__EFMigrationsHistory", "categorization"));
        });

        services.AddDbContext<SalaryDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                b.MigrationsHistoryTable("__EFMigrationsHistory", "salary"));
        });

        services.AddDbContext<DocumentsDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                b.MigrationsHistoryTable("__EFMigrationsHistory", "documents"));
        });

        services.AddDbContext<DataProtectionKeysDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                b.MigrationsHistoryTable("__EFMigrationsHistory", "security"));
        });

        services.AddDbContext<CreditCardsDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                b.MigrationsHistoryTable("__EFMigrationsHistory", "loans_credit_cards"));
        });

        services.AddDbContext<CarFinanceDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                b.MigrationsHistoryTable("__EFMigrationsHistory", "loans_car_finance"));
        });

        services.AddDbContext<TransfersDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                    b.MigrationsHistoryTable("__EFMigrationsHistory", "transfers"))
                .UseSeeding(SystemTransferRuleSeeder.Seed)
                .UseAsyncSeeding(SystemTransferRuleSeeder.SeedAsync);
        });

        return services;
    }

    /// <summary>
    /// Applies pending database migrations and synchronizes existing protected values with the configured encryption state.
    /// </summary>
    /// <param name="services">The service provider.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    /// Encryption rewrites run only after every schema migration has completed successfully.
    /// </remarks>
    public static async Task ApplyMigrationsAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var capitecDb = scope.ServiceProvider.GetRequiredService<CapitecBankDbContext>();
        await capitecDb.Database.MigrateAsync();

        var discoveryDb = scope.ServiceProvider.GetRequiredService<DiscoveryBankDbContext>();
        await discoveryDb.Database.MigrateAsync();

        var settingsDb = scope.ServiceProvider.GetRequiredService<SettingsDbContext>();
        await settingsDb.Database.MigrateAsync();

        var authDb = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        await authDb.Database.MigrateAsync();

        var chatDb = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        await chatDb.Database.MigrateAsync();

        var savingsDb = scope.ServiceProvider.GetRequiredService<SavingsDbContext>();
        await savingsDb.Database.MigrateAsync();

        var budgetsDb = scope.ServiceProvider.GetRequiredService<BudgetsDbContext>();
        await budgetsDb.Database.MigrateAsync();

        var standardBankPetrolCardDb = scope.ServiceProvider.GetRequiredService<StandardBankPetrolCardDbContext>();
        await standardBankPetrolCardDb.Database.MigrateAsync();

        var categorizationDb = scope.ServiceProvider.GetRequiredService<CategorizationDbContext>();
        await categorizationDb.Database.MigrateAsync();

        var salaryDb = scope.ServiceProvider.GetRequiredService<SalaryDbContext>();
        await salaryDb.Database.MigrateAsync();

        var documentsDb = scope.ServiceProvider.GetRequiredService<DocumentsDbContext>();
        await documentsDb.Database.MigrateAsync();

        var creditCardsDb = scope.ServiceProvider.GetRequiredService<CreditCardsDbContext>();
        await creditCardsDb.Database.MigrateAsync();

        var carFinanceDb = scope.ServiceProvider.GetRequiredService<CarFinanceDbContext>();
        await carFinanceDb.Database.MigrateAsync();

        var transfersDb = scope.ServiceProvider.GetRequiredService<TransfersDbContext>();
        await transfersDb.Database.MigrateAsync();

        var dataProtectionKeysDb = scope.ServiceProvider.GetRequiredService<DataProtectionKeysDbContext>();
        await dataProtectionKeysDb.Database.MigrateAsync();

        var encryptionMigration = scope.ServiceProvider.GetRequiredService<IDataEncryptionMigrationService>();
        await encryptionMigration.ApplyAsync();
    }
}
