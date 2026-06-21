using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Configurations
{
    public class DiscoveryAccountConfiguration : IEntityTypeConfiguration<DiscoveryAccount>
    {
        public void Configure(EntityTypeBuilder<DiscoveryAccount> builder)
        {
            builder.ToTable("Accounts");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id).UseIdentityByDefaultColumn();

            builder.Property(x => x.AccountNumber).IsRequired();

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(120);

            builder.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(x => x.SavingsName)
                .HasMaxLength(120);

            builder.Property(x => x.UtilizationTargetPercent)
                .HasPrecision(5, 2);

            builder.Property(x => x.AccountType).IsRequired();

            builder.HasIndex(x => new { x.UserId, x.AccountNumber })
                .IsUnique();
        }
    }
}
