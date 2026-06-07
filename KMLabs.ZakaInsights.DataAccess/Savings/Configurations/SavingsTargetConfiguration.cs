using KMLabs.ZakaInsights.DataAccess.Savings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Savings.Configurations
{
    public sealed class SavingsTargetConfiguration : IEntityTypeConfiguration<SavingsTarget>
    {
        public void Configure(EntityTypeBuilder<SavingsTarget> builder)
        {
            builder.ToTable("Targets");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).UseIdentityByDefaultColumn();

            builder.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(120);

            builder.Property(x => x.TargetAmount)
                .HasPrecision(18, 2);

            builder.Property(x => x.SavedAmount)
                .HasPrecision(18, 2);

            builder.Property(x => x.TargetDate)
                .IsRequired();

            builder.Property(x => x.CreatedAtUtc)
                .IsRequired();

            builder.HasIndex(x => x.UserId);
        }
    }
}
