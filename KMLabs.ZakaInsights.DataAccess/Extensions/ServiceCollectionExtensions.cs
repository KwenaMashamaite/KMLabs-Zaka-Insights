using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Budgets.Context;
using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
using KMLabs.ZakaInsights.DataAccess.Savings.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDataAccess(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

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

        services.AddDbContext<CategorizationDbContext>(options =>
        {
            options.UseNpgsql(connectionString, b =>
                b.MigrationsHistoryTable("__EFMigrationsHistory", "categorization"));
        });

        return services;
    }

    public static async Task ApplyMigrationsAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var capitecDb = scope.ServiceProvider.GetRequiredService<CapitecBankDbContext>();
        await capitecDb.Database.MigrateAsync();

        var discoveryDb = scope.ServiceProvider.GetRequiredService<DiscoveryBankDbContext>();
        await discoveryDb.Database.MigrateAsync();

        var authDb = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        await authDb.Database.MigrateAsync();

        var savingsDb = scope.ServiceProvider.GetRequiredService<SavingsDbContext>();
        await savingsDb.Database.MigrateAsync();

        var budgetsDb = scope.ServiceProvider.GetRequiredService<BudgetsDbContext>();
        await budgetsDb.Database.MigrateAsync();

        var categorizationDb = scope.ServiceProvider.GetRequiredService<CategorizationDbContext>();
        await categorizationDb.Database.MigrateAsync();
    }
}
