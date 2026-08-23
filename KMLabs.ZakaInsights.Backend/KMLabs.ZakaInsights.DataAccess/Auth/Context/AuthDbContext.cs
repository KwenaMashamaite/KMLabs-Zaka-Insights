using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Security;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Auth.Context
{
    /// <summary>
    /// Provides access to authentication data, user settings, and the applied database encryption state.
    /// </summary>
    public class AuthDbContext : DbContext
    {
        private readonly IDataEncryptor _dataEncryptor;

        /// <summary>
        /// Initializes a new instance of the <see cref="AuthDbContext"/> class.
        /// </summary>
        /// <param name="options">The context options.</param>
        /// <param name="dataEncryptor">The service used by encrypted property value conversions.</param>
        public AuthDbContext(DbContextOptions<AuthDbContext> options, IDataEncryptor dataEncryptor)
            : base(options)
        {
            _dataEncryptor = dataEncryptor;
        }

        /// <summary>
        /// Gets the registered authentication users.
        /// </summary>
        public DbSet<AuthUser> Users => Set<AuthUser>();

        /// <summary>
        /// Gets the issued authentication access tokens.
        /// </summary>
        public DbSet<AuthAccessToken> AccessTokens => Set<AuthAccessToken>();

        /// <summary>
        /// Gets user-managed personal access tokens.
        /// </summary>
        public DbSet<PersonalAccessToken> PersonalAccessTokens => Set<PersonalAccessToken>();

        /// <summary>
        /// Gets the user-specific application settings.
        /// </summary>
        public DbSet<UserSettings> UserSettings => Set<UserSettings>();

        /// <summary>
        /// Gets the singleton state describing the encryption rewrite applied to existing values.
        /// </summary>
        public DbSet<DataEncryptionState> DataEncryptionState => Set<DataEncryptionState>();

        /// <inheritdoc />
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("auth");

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(AuthDbContext).Assembly,
                type => type.Namespace != null && type.Namespace.Contains("Auth"));

            modelBuilder.ApplyDataEncryption(_dataEncryptor);

            base.OnModelCreating(modelBuilder);
        }
    }
}
