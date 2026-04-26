using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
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
    }
}
