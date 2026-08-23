using KMLabs.ZakaInsights.DataAccess.Salary.Entities;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Security;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Salary.Context
{
    /// <summary>
    /// Provides access to salary persistence.
    /// </summary>
    public sealed class SalaryDbContext : DbContext
    {
        private readonly IDataEncryptor _dataEncryptor;

        /// <summary>
        /// Initializes a new instance of the <see cref="SalaryDbContext"/> class.
        /// </summary>
        /// <param name="options">The context options.</param>
        /// <param name="dataEncryptor">The service used by encrypted property value conversions.</param>
        public SalaryDbContext(DbContextOptions<SalaryDbContext> options, IDataEncryptor dataEncryptor)
            : base(options)
        {
            _dataEncryptor = dataEncryptor;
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

            modelBuilder.ApplyDataEncryption(_dataEncryptor);

            base.OnModelCreating(modelBuilder);
        }
    }
}
