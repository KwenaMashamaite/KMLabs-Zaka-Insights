using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Security;
using KMLabs.ZakaInsights.DataAccess.Transfers.Entities;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Transfers.Context
{
    /// <summary>Provides persistence for system and customer-defined transfer matching rules.</summary>
    public sealed class TransfersDbContext : DbContext
    {
        private readonly IDataEncryptor _dataEncryptor;

        /// <summary>Creates the transfers data context.</summary>
        /// <param name="options">The context configuration.</param>
        /// <param name="dataEncryptor">The service that protects sensitive financial values.</param>
        public TransfersDbContext(
            DbContextOptions<TransfersDbContext> options,
            IDataEncryptor dataEncryptor)
            : base(options)
        {
            _dataEncryptor = dataEncryptor;
        }

        /// <summary>Gets customer-defined transfer rules.</summary>
        public DbSet<TransferRule> TransferRules => Set<TransferRule>();

        /// <summary>Gets the built-in transfer rule definitions.</summary>
        public DbSet<SystemTransferRule> SystemTransferRules => Set<SystemTransferRule>();

        /// <inheritdoc />
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("transfers");

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(TransfersDbContext).Assembly,
                type => type.Namespace != null && type.Namespace.Contains("Transfers"));

            modelBuilder.ApplyDataEncryption(_dataEncryptor);

            base.OnModelCreating(modelBuilder);
        }
    }
}
