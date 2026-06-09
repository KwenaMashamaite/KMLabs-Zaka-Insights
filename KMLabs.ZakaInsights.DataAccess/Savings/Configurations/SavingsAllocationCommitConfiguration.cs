using KMLabs.ZakaInsights.DataAccess.Savings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Savings.Configurations
{
    public sealed class SavingsAllocationCommitConfiguration : IEntityTypeConfiguration<SavingsAllocationCommit>
    {
        public void Configure(EntityTypeBuilder<SavingsAllocationCommit> builder)
        {
            builder.ToTable("AllocationCommits");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).UseIdentityByDefaultColumn();

            builder.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(x => x.AccountNumber)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(x => x.Amount)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.CommittedBalance)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.IsAutomatic)
                .IsRequired();

            builder.Property(x => x.CreatedAtUtc)
                .IsRequired();

            builder.HasIndex(x => new { x.UserId, x.GoalId });

            builder.HasOne(x => x.Goal)
                .WithMany(x => x.AllocationCommits)
                .HasForeignKey(x => x.GoalId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
