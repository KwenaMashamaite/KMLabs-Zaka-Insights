using KMLabs.ZakaInsights.DataAccess.Salary.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Salary.Configurations
{
    /// <summary>
    /// Configures payslip line item persistence.
    /// </summary>
    public sealed class PaySlipItemConfiguration : IEntityTypeConfiguration<PaySlipItem>
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<PaySlipItem> builder)
        {
            builder.ToTable("PaySlipItems");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).UseIdentityByDefaultColumn();
            builder.Property(x => x.PaySlipItemTypeId).IsRequired().HasConversion<int>();
            builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
            builder.Property(x => x.Description).HasMaxLength(500);
            builder.Property(x => x.Amount).IsRequired();

            builder.HasOne(x => x.PaySlipItemType)
                .WithMany(x => x.Items)
                .HasForeignKey(x => x.PaySlipItemTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
