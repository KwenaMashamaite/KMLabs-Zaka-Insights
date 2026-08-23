using KMLabs.ZakaInsights.DataAccess.Salary.Entities;
using KMLabs.ZakaInsights.DataAccess.Salary.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Salary.Configurations
{
    /// <summary>
    /// Configures payslip line item type persistence.
    /// </summary>
    public sealed class PaySlipItemTypeConfiguration : IEntityTypeConfiguration<PaySlipItemTypeEntity>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<PaySlipItemTypeEntity> builder)
        {
            builder.ToTable("PaySlipItemTypes");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).HasConversion<int>();
            builder.Property(x => x.Name).IsRequired().HasMaxLength(100);
            builder.Property(x => x.Description).IsRequired().HasMaxLength(250);

            builder.HasData(
                new PaySlipItemTypeEntity
                {
                    Id = PaySlipItemType.CostToCompany,
                    Name = "Cost to company",
                    Description = "Cost to company line items"
                },
                new PaySlipItemTypeEntity
                {
                    Id = PaySlipItemType.Earnings,
                    Name = "Earnings",
                    Description = "Earnings line items"
                },
                new PaySlipItemTypeEntity
                {
                    Id = PaySlipItemType.Deductions,
                    Name = "Deductions",
                    Description = "Deductions line items"
                });
        }
    }
}
