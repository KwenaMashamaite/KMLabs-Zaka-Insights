using KMLabs.ZakaInsights.DataAccess.Savings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Savings.Configurations
{
    public sealed class SavingsAllocationConfiguration : IEntityTypeConfiguration<SavingsAllocation>
    {
        public void Configure(EntityTypeBuilder<SavingsAllocation> builder)
        {
            builder.ToTable("Allocations");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).UseIdentityByDefaultColumn();

            builder.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(x => x.Amount)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.CreatedAtUtc)
                .IsRequired();

            builder.HasIndex(x => new { x.UserId, x.TargetId });

            builder.HasOne(x => x.Commit)
                .WithMany(x => x.Allocations)
                .HasForeignKey(x => x.CommitId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Target)
                .WithMany(x => x.Allocations)
                .HasForeignKey(x => x.TargetId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
