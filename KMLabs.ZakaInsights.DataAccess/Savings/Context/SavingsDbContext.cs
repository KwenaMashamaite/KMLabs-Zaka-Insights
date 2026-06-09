using KMLabs.ZakaInsights.DataAccess.Savings.Entities;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Savings.Context
{
    public sealed class SavingsDbContext : DbContext
    {
        public SavingsDbContext(DbContextOptions<SavingsDbContext> options)
            : base(options)
        {
        }

        public DbSet<SavingsGoal> Goals => Set<SavingsGoal>();

        public DbSet<SavingsTarget> Targets => Set<SavingsTarget>();

        public DbSet<SavingsAllocationCommit> AllocationCommits => Set<SavingsAllocationCommit>();

        public DbSet<SavingsAllocation> Allocations => Set<SavingsAllocation>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("savings");

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(SavingsDbContext).Assembly,
                type => type.Namespace != null && type.Namespace.Contains("Savings"));

            base.OnModelCreating(modelBuilder);
        }
    }
}
