using KMLabs.ZakaInsights.DataAccess.Savings.Entities;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Savings.Context
{
    /// <summary>
    /// Provides persistence for savings goals, targets, commitments and allocations.
    /// </summary>
    public sealed class SavingsDbContext : DbContext
    {
        private readonly KMLabs.ZakaInsights.DataAccess.Interfaces.IDataEncryptor _dataEncryptor;

        /// <summary>
        /// Initializes a new instance of the <see cref="SavingsDbContext"/> class.
        /// </summary>
        /// <param name="options">The options used to configure the database context.</param>
        /// <param name="dataEncryptor">The service that protects sensitive values stored by the context.</param>
        public SavingsDbContext(
            DbContextOptions<SavingsDbContext> options,
            KMLabs.ZakaInsights.DataAccess.Interfaces.IDataEncryptor dataEncryptor)
            : base(options)
        {
            _dataEncryptor = dataEncryptor;
        }

        /// <summary>Gets the savings goals.</summary>
        public DbSet<SavingsGoal> Goals => Set<SavingsGoal>();

        /// <summary>Gets the savings targets.</summary>
        public DbSet<SavingsTarget> Targets => Set<SavingsTarget>();

        /// <summary>Gets the committed savings allocations.</summary>
        public DbSet<SavingsAllocationCommit> AllocationCommits => Set<SavingsAllocationCommit>();

        /// <summary>Gets the savings allocations.</summary>
        public DbSet<SavingsAllocation> Allocations => Set<SavingsAllocation>();

        /// <inheritdoc />
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("savings");

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(SavingsDbContext).Assembly,
                type => type.Namespace != null && type.Namespace.Contains("Savings"));

            KMLabs.ZakaInsights.DataAccess.Security.EncryptedModelBuilderExtensions.ApplyDataEncryption(
                modelBuilder,
                _dataEncryptor);

            base.OnModelCreating(modelBuilder);
        }
    }
}
