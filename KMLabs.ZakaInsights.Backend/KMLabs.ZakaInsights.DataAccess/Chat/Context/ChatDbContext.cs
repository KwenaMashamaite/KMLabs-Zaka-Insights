using KMLabs.ZakaInsights.DataAccess.Chat.Entities;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Security;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Chat.Context
{
    /// <summary>
    /// Provides access to persistent AI conversation history and applies encryption converters
    /// to sensitive titles, agent messages, and customer-visible transcripts.
    /// </summary>
    public sealed class ChatDbContext : DbContext
    {
        private readonly IDataEncryptor _dataEncryptor;

        /// <summary>
        /// Creates the chat data context.
        /// </summary>
        /// <param name="options">The configured database options.</param>
        /// <param name="dataEncryptor">The service used by encrypted property conversions.</param>
        public ChatDbContext(
            DbContextOptions<ChatDbContext> options,
            IDataEncryptor dataEncryptor)
            : base(options)
        {
            _dataEncryptor = dataEncryptor;
        }

        /// <summary>
        /// Gets the encrypted persistent AI conversations available to storage implementations.
        /// </summary>
        public DbSet<ChatSession> ChatSessions => Set<ChatSession>();

        /// <summary>Gets persisted per-account read and write grants.</summary>
        public DbSet<AgentToolPermission> AgentToolPermissions => Set<AgentToolPermission>();

        /// <summary>Gets explicit grants beneath the parent capability sub-area.</summary>
        public DbSet<AgentToolOperationPermission> AgentToolOperationPermissions => Set<AgentToolOperationPermission>();

        /// <inheritdoc />
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("chat");
            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(ChatDbContext).Assembly,
                type => type.Namespace != null && type.Namespace.Contains(".Chat."));
            modelBuilder.ApplyDataEncryption(_dataEncryptor);
            base.OnModelCreating(modelBuilder);
        }
    }
}
