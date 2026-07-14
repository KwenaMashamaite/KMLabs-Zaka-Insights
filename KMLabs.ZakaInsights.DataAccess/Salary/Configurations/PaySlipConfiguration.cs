using KMLabs.ZakaInsights.DataAccess.Salary.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Salary.Configurations
{
    /// <summary>
    /// Configures payslip persistence.
    /// </summary>
    public sealed class PaySlipConfiguration : IEntityTypeConfiguration<PaySlip>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<PaySlip> builder)
        {
            builder.ToTable("PaySlips");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).UseIdentityByDefaultColumn();
            builder.Property(x => x.UserId).IsRequired().HasMaxLength(64);
            builder.Property(x => x.Provider).IsRequired().HasMaxLength(80);
            builder.Property(x => x.SalaryMonth).IsRequired();
            builder.Property(x => x.CostToCompany).IsRequired();
            builder.Property(x => x.GrossPay).IsRequired();
            builder.Property(x => x.TotalDeductions).IsRequired();
            builder.Property(x => x.NettPay).IsRequired();
            builder.Property(x => x.UploadedAtUtc).IsRequired();

            builder.HasIndex(x => new { x.UserId, x.Provider, x.SalaryMonth }).IsUnique();

            builder.HasMany(x => x.Items)
                .WithOne(x => x.PaySlip)
                .HasForeignKey(x => x.PaySlipId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
