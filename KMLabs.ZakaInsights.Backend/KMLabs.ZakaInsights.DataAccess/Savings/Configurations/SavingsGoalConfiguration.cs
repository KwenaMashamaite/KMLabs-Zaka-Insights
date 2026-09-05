using KMLabs.ZakaInsights.DataAccess.Savings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Savings.Configurations
{
    public sealed class SavingsGoalConfiguration : IEntityTypeConfiguration<SavingsGoal>
    {
        public void Configure(EntityTypeBuilder<SavingsGoal> builder)
        {
            builder.ToTable("Goals");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).UseIdentityByDefaultColumn();

            builder.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(x => x.AccountNumber)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(120);

            builder.Property(x => x.Status)
                .IsRequired()
                .HasMaxLength(32);

            builder.Property(x => x.TargetAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.OpeningBalance)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.ClosingBalance)
                .HasPrecision(18, 2);

            builder.Property(x => x.AutoCommitAllocations)
                .IsRequired();

            builder.Property(x => x.CreatedAtUtc)
                .IsRequired();

            builder.Property(x => x.CompletedAtUtc);

            builder.Property(x => x.StartDate)
                .IsRequired();

            builder.Property(x => x.TargetDate)
                .IsRequired();

            builder.HasIndex(x => new { x.UserId, x.AccountNumber });
        }
    }
}
