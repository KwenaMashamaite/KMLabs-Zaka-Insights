using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Auth.Context
{
    public class AuthDbContext : DbContext
    {
        public AuthDbContext(DbContextOptions<AuthDbContext> options)
            : base(options)
        {
        }

        public DbSet<AuthUser> Users => Set<AuthUser>();

        public DbSet<AuthAccessToken> AccessTokens => Set<AuthAccessToken>();

        public DbSet<UserSettings> UserSettings => Set<UserSettings>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("auth");

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(AuthDbContext).Assembly,
                type => type.Namespace != null && type.Namespace.Contains("Auth"));

            base.OnModelCreating(modelBuilder);
        }
    }
}
