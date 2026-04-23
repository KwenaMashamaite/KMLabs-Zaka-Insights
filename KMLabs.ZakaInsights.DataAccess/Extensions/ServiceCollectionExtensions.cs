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

        return services;
    }

    public static async Task ApplyMigrationsAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();

        // Migrations
        var capitecDb = scope.ServiceProvider.GetRequiredService<CapitecBankDbContext>();
        await capitecDb.Database.MigrateAsync();
    }
}