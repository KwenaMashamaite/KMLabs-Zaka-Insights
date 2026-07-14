using KMLabs.ZakaInsights.DataAccess.Salary.Entities;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Salary.Context
{
    /// <summary>
    /// Provides access to salary persistence.
    /// </summary>
    public sealed class SalaryDbContext : DbContext
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SalaryDbContext"/> class.
        /// </summary>
        /// <param name="options">The context options.</param>
        public SalaryDbContext(DbContextOptions<SalaryDbContext> options)
            : base(options)
        {
        }

        /// <summary>
        /// Gets the payslips.
        /// </summary>
        public DbSet<PaySlip> PaySlips => Set<PaySlip>();

        /// <summary>
        /// Gets the payslip line items.
        /// </summary>
        public DbSet<PaySlipItem> PaySlipItems => Set<PaySlipItem>();

        /// <summary>
        /// Gets the payslip line item types.
        /// </summary>
        public DbSet<PaySlipItemTypeEntity> PaySlipItemTypes => Set<PaySlipItemTypeEntity>();

        /// <inheritdoc />
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("salary");

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(SalaryDbContext).Assembly,
                type => type.Namespace != null && type.Namespace.Contains("Salary"));

            base.OnModelCreating(modelBuilder);
        }
    }
}
